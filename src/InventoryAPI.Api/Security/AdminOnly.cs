using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace InventoryAPI.Api.Security
{
    /// <summary>
    /// Restricts an endpoint to the Admin and SuperAdmin roles. The JwtBearer scheme is named
    /// because AddIdentity makes the Identity cookie the default scheme; without it the role check
    /// would look at a cookie the API never issues.
    /// </summary>
    public sealed class AdminOnlyAttribute : AuthorizeAttribute
    {
        public AdminOnlyAttribute()
        {
            Roles = "Admin,SuperAdmin";
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme;
        }
    }
}
