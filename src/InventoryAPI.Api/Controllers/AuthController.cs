using InventoryAPI.Application.DTOs.Auth;
using InventoryAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InventoryAPI.Api.Controllers
{
    //[Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    //[ApiVersion("1.0")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Self-registration is open, but the caller can only grant roles they are entitled to:
        /// anonymous callers and plain users always get <c>User</c>, an Admin may create
        /// <c>Admin</c>/<c>User</c>, and only a SuperAdmin may create another SuperAdmin.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto request)
        {
            request.Role = await ResolveGrantableRoleAsync(request.Role);
            var result = await _authService.RegisterAsync(request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto request)
        {
            var result = await _authService.LoginAsync(request);
            return result.Success ? Ok(result) : Unauthorized(result);
        }

        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
        {
            var result = await _authService.RefreshTokenAsync(request.Token, request.RefreshToken);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("logout")]
        public async Task<ActionResult> LogOut()
        {
            await _authService.LogoutAsync();
            return Ok(new { message = "User logged out successfully." });
        }

        [HttpGet("roles")]
        public async Task<ActionResult> GetRoles()
        {
            var roles = await _authService.GetRolesAsync();
            return Ok(roles);
        }

        [HttpGet("menus")]
        public IActionResult GetMenus()
        {
            var menus = new object[]
            {
                new {
                    title = "Master & Security",
                    url = "#",
                    icon = "LockKeyholeOpen",
                    isActive = true,
                    items = new object[]
                    {
                        new { title = "User Create", url = "/dashboard/admin/user-create" },
                        new { title = "User Permissions", url = "/dashboard/user-permissions" },
                        new { title = "Brand", url = "/dashboard/brands" },
                        new { title = "Categorys", url = "/dashboard/categorys" },
                        new { title = "Suppliers", url = "/dashboard/suppliers" },
                        new { title = "Custumers", url = "/dashboard/custumers" },
                        new { title = "Product", url = "/dashboard/products" }
                    }
                },
                new {
                    title = "Transactions",
                    url = "#",
                    icon = "DollarSign",
                    items = new object[]
                    {
                        new { title = "Purchases", url = "/dashboard/purchase" },
                        new { title = "Purchase Returns", url = "/dashboard/purchase-returns" },
                        new { title = "Sale", url = "/dashboard/sales" },
                        new { title = "Sale Returns", url = "/dashboard/sales-returns" },
                        new { title = "Accounts", url = "/dashboard/accounts" }
                    }
                },
                new {
                    title = "Reports",
                    url = "#",
                    icon = "PieChart",
                    items = new object[]
                    {
                        new { title = "Stock Report", url = "/dashboard/stock-report" },
                        new { title = "Purchases History", url = "/dashboard/purchases-history" },
                        new { title = "Sale Report", url = "/dashboard/sales-report" },
                        new { title = "Accounts Reports", url = "/dashboard/accounts-reports" }
                    }
                },
                new {
                    title = "Settings",
                    url = "#",
                    icon = "Settings2",
                    items = new object[]
                    {
                        new { title = "General", url = "/dashboard/general" }
                    }
                }
            };

            return Ok(menus);
        }

        private const string SuperAdminRole = "SuperAdmin";
        private const string AdminRole = "Admin";
        private const string UserRole = "User";

        /// <summary>
        /// Downgrades the requested role to what the caller may grant. Register is anonymous,
        /// so the default scheme never runs for it; the bearer token (if any) is read explicitly.
        /// </summary>
        private async Task<string> ResolveGrantableRoleAsync(string? requestedRole)
        {
            if (string.IsNullOrWhiteSpace(requestedRole) || requestedRole.Equals(UserRole, StringComparison.OrdinalIgnoreCase))
                return UserRole;

            var auth = await HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            var caller = auth.Succeeded ? auth.Principal : null;

            if (caller?.IsInRole(SuperAdminRole) == true)
                return requestedRole;

            if (caller?.IsInRole(AdminRole) == true && requestedRole.Equals(AdminRole, StringComparison.OrdinalIgnoreCase))
                return AdminRole;

            return UserRole;
        }
    }
}
