using InventoryAPI.Api.Middleware;

namespace InventoryAPI.Api.Extensions
{
    public static class MiddlewareExtensions
    {
        public static WebApplication UseCustomMiddleware(this WebApplication app)
        {
            app.UseHttpsRedirection();
            app.UseAuthorization();

            // Add the Request + Exception logging middleware
            app.UseMiddleware<RequestExceptionLoggingMiddleware>();

            return app;
        }
    }
}
