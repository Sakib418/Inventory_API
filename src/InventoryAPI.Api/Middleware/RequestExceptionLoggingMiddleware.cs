using InventoryAPI.Application.Exceptions;
using Serilog;
using System.Diagnostics;
using System.Text;

namespace InventoryAPI.Api.Middleware
{
    public class RequestExceptionLoggingMiddleware
    {
        private readonly RequestDelegate _next;

        public RequestExceptionLoggingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew();

            // Allow the request body to be re-read after model binding so we can
            // include the payload in the log if the request fails.
            context.Request.EnableBuffering();

            try
            {
                // Log incoming request
                Log.Information("Incoming Request: {Method} {Path} from {IP}",
                    context.Request.Method,
                    context.Request.Path,
                    context.Connection.RemoteIpAddress);

                await _next(context); // Call next middleware
            }
            catch (Exception ex) when (FindBusinessRule(ex) is { } rule && !context.Response.HasStarted)
            {
                // A rejected request (insufficient stock, over-return, ...), not a server fault:
                // report it as 400 with the rule's message so the client can show it.
                Log.Warning("Request rejected: {Method} {Path} -> {Message}",
                    context.Request.Method, context.Request.Path, rule.Message);

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new { error = rule.Message });
            }
            catch (Exception ex)
            {
                var payload = await ReadRequestBodyAsync(context.Request);

                // Developer-friendly summary: exception type + message + where it
                // came from + the request payload. Full stack trace is kept at
                // Debug level so the default log stays readable.
                Log.Error("Request failed: {Method} {Path} -> {ExceptionType}: {Message}{NewLine}Source: {Source}{NewLine}Payload: {Payload}",
                    context.Request.Method,
                    context.Request.Path,
                    ex.GetType().Name,
                    ex.Message,
                    Environment.NewLine,
                    ex.TargetSite?.DeclaringType?.FullName + "." + ex.TargetSite?.Name,
                    Environment.NewLine,
                    payload);

                Log.Debug(ex, "Full exception detail for {Method} {Path}",
                    context.Request.Method,
                    context.Request.Path);

                context.Response.StatusCode = 500;
                await context.Response.WriteAsync("An unexpected error occurred.");
            }
            finally
            {
                stopwatch.Stop();

                // Log outgoing response
                Log.Information("Response: {Method} {Path} {StatusCode} processed in {ElapsedMilliseconds} ms",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds);
            }
        }

        private static BusinessRuleException? FindBusinessRule(Exception? ex)
        {
            for (; ex is not null; ex = ex.InnerException)
                if (ex is BusinessRuleException rule)
                    return rule;
            return null;
        }

        private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
        {
            try
            {
                if (!request.Body.CanSeek)
                    return "<body not readable>";

                request.Body.Position = 0;
                using var reader = new StreamReader(
                    request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                request.Body.Position = 0;

                return string.IsNullOrWhiteSpace(body) ? "<empty>" : body;
            }
            catch (Exception ex)
            {
                return $"<failed to read body: {ex.Message}>";
            }
        }
    }
}
