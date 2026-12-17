using Microsoft.AspNetCore.Identity;

namespace InventoryAPI.Infrastructure.Identity
{
    // Identity-bound user lives in Infrastructure: it derives from IdentityUser, a framework
    // type, so it must not sit in the framework-free Domain layer.
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string FullName { get; set; }

        // Refresh token fields
        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }
    }
}
