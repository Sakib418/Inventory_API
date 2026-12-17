using InventoryAPI.Application.DTOs.Auth;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly IConfiguration _config;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration config,
            RoleManager<IdentityRole<Guid>> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
            _roleManager = roleManager;
        }

        // ✅ Register new user with refresh token
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto request)
        {
            var user = new ApplicationUser
            {
                UserName = request.Username,
                Email = request.Email,
                FullName = request.FullName
            };

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return new AuthResponseDto { Error = string.Join(", ", result.Errors.Select(e => e.Description)) };

            // Assign role (default User role)
            await _userManager.AddToRoleAsync(user, request.Role ?? "User");

            return await GenerateTokensAsync(user);
        }

        // ✅ Login existing user and issue tokens
        public async Task<AuthResponseDto> LoginAsync(LoginDto request)
        {
            var user =  await _userManager.FindByNameAsync(request.Username)
           ?? await _userManager.FindByEmailAsync(request.Username);
            if (user == null)
                return new AuthResponseDto { Error = "Invalid credentials" };

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!result.Succeeded)
                return new AuthResponseDto { Error = "Invalid credentials" };

            return await GenerateTokensAsync(user);
        }

        // ✅ Refresh token flow (rotate refresh token)
        public async Task<AuthResponseDto> RefreshTokenAsync(string token, string refreshToken)
        {
            var user = _userManager.Users.FirstOrDefault(u => u.RefreshToken == refreshToken);

            if (user == null)
                return new AuthResponseDto { Error = "Invalid refresh token" };

            if (user.RefreshTokenExpiryTime == null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                return new AuthResponseDto { Error = "Refresh token expired" };

            // Rotate token (old one becomes invalid)
            return await GenerateTokensAsync(user);
        }

        // ✅ Generate JWT + Refresh token and persist to DB
        private async Task<AuthResponseDto> GenerateTokensAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // Add role claims
            authClaims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Secret"]));

            var token = new JwtSecurityToken(
                issuer: _config["JWT:ValidIssuer"],
                audience: _config["JWT:ValidAudience"],
                expires: DateTime.UtcNow.AddHours(3),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            // Generate a new refresh token
            var refreshToken = GenerateRefreshToken();
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7); // valid for 7 days
            await _userManager.UpdateAsync(user);

            return new AuthResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                RefreshToken = refreshToken,
                Expiration = token.ValidTo
            };
        }

        // ✅ Generate secure random refresh token
        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        // ✅ Logout user
        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }

        // ✅ Get all roles
        public async Task<List<RoleDto>> GetRolesAsync()
        {
            return await _roleManager.Roles
                .Select(r => new RoleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    NormalizedName = r.NormalizedName,
                    ConcurrencyStamp = r.ConcurrencyStamp
                })
                .ToListAsync();
        }
    }
}
