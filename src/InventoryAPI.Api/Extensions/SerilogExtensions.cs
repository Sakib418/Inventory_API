using Serilog;

namespace InventoryAPI.Api.Extensions
{
    public static class SerilogExtensions
    {
        public static IHostBuilder UseSerilogLogging(this IHostBuilder hostBuilder)
        {
            return hostBuilder.UseSerilog((context, services, configuration) =>
            {
                configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .Enrich.FromLogContext();

                // With no "Serilog:WriteTo" in configuration (a fresh checkout, a minimal
                // appsettings), Serilog has no sinks and the app logs nothing at all, including
                // startup and request failures. Fall back to the console, which Azure also captures.
                if (!context.Configuration.GetSection("Serilog:WriteTo").Exists())
                {
                    configuration
                        .MinimumLevel.Information()
                        .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
                        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
                        .WriteTo.Console();
                }
            });
        }

        public static void LogApplicationStart()
        {
            Log.Information("InventoryAPI starting up...");
        }

        public static void LogApplicationStop()
        {
            Log.Information("InventoryAPI shutting down...");
            Log.CloseAndFlush();
        }
    }
}
