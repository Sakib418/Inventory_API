using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InventoryAPI.Api.Security
{
    /// <summary>
    /// Lets a report download through with either a valid JWT (fetch/axios calls) or a ticket
    /// issued for exactly this request (<c>window.open</c> calls, which cannot send headers).
    /// Anything else gets a 401. Put it on an action that is also <c>[AllowAnonymous]</c>, so the
    /// global JWT policy does not reject ticket-only requests before this runs.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ReportAccessAttribute(string endpoint) : Attribute, IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;

            // [AllowAnonymous] skips the default scheme, and the default is Identity's cookie
            // anyway, so authenticate the bearer token explicitly.
            var jwt = await http.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            if (jwt.Succeeded)
            {
                http.User = jwt.Principal!;
                return;
            }

            var tickets = http.RequestServices.GetRequiredService<ReportTickets>();
            var query = http.Request.Query.Select(q => new KeyValuePair<string, string>(q.Key, q.Value.ToString()));
            if (tickets.IsValidFor(http.Request.Query[ReportTickets.QueryKey], endpoint, query))
                return;

            context.Result = new UnauthorizedResult();
        }
    }
}
