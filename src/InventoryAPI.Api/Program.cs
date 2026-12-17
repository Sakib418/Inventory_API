using InventoryAPI.Api.Extensions;
using InventoryAPI.Application;
using InventoryAPI.Infrastructure;
using InventoryAPI.Infrastructure.Identity;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// --------------------
// Serilog
// --------------------
builder.Host.UseSerilogLogging();

// --------------------
// Add services
// --------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpContextAccessor();

// --------------------
// Health Checks (used by Azure App Service health probe / load balancers)
// --------------------
builder.Services.AddHealthChecks();

// --------------------
// Swagger Configuration (with Bearer token support)
// --------------------
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter 'Bearer {your token}'"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// --------------------
// CORS Configuration
// --------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontends", policy =>
    {
        policy.SetIsOriginAllowed(origin => true) // Allow requests from any origin
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });

    options.AddPolicy("AllowNextJS", policy =>
    {
        policy.AllowAnyOrigin()   // Allow requests from any origin
              .AllowAnyHeader()   // Allow any HTTP header
              .AllowAnyMethod();  // Allow GET, POST, PUT, DELETE, etc.
    });

});

// --------------------
// JWT Authentication Configuration
// --------------------
var jwtSettings = builder.Configuration.GetSection("JWT");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["ValidIssuer"],
        ValidAudience = jwtSettings["ValidAudience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Secret"]))
    };

    // 👇 Add this to log validation errors in console
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(context.Exception, "JWT validation failed");

            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogInformation("JWT validated successfully for {User}", context.Principal?.Identity?.Name);
            return Task.CompletedTask;
        }
    };
});

// --------------------
// Authorization: every endpoint requires a valid JWT unless it opts out with [AllowAnonymous]
// (login/register/refresh, the report downloads, /health and /). The scheme is named
// explicitly because AddIdentity later makes the Identity cookie the default scheme.
// --------------------
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
});

// Short-lived report download tickets for window.open (see Security/ReportTickets).
builder.Services.AddSingleton<InventoryAPI.Api.Security.ReportTickets>();

// --------------------
// Application + Infrastructure layers
// --------------------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = string.Empty;
    options.AccessDeniedPath = string.Empty;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// --------------------
// Seed Default Roles
// --------------------
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    try
    {
        // Applies migrations (schema + stored procedures + reference data) and seeds Identity.
        await DbInitializer.InitializeAsync(scope.ServiceProvider, app.Environment, app.Configuration);
    }
    catch (Exception ex)
    {
        Serilog.Log.Fatal(ex, "Database initialization/seeding failed during startup");

        // In Development, fail loudly: a half-applied migration otherwise looks like a working
        // app with mysteriously empty endpoints. In Production keep booting, so the cause is
        // diagnosable through the log stream rather than an opaque ANCM 500.30.
        if (app.Environment.IsDevelopment())
            throw;
    }
}

// --------------------
// Middleware + Swagger + Auth + CORS
// --------------------
// Swagger is enabled in Development by default. In Production it stays OFF unless
// explicitly turned on via the "Swagger:Enabled" config flag (e.g. an Azure App Setting),
// so it can be toggled without a redeploy and is never exposed by accident.
var swaggerEnabled = app.Environment.IsDevelopment()
    || app.Configuration.GetValue<bool>("Swagger:Enabled");

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable CORS (use your preferred policy)
app.UseCors("AllowNextJS");

// Add Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Custom Middleware
app.UseCustomMiddleware();

// Map Controllers
app.MapControllers();

// --------------------
// Health check + friendly root (avoids a bare 404 on the landing page)
// --------------------
app.MapHealthChecks("/health").AllowAnonymous();

// Root "/" returns a small status payload, or sends users to Swagger when it's enabled.
app.MapGet("/", () => swaggerEnabled
    ? Results.Redirect("/swagger")
    : Results.Ok(new
    {
        name = "InventoryAPI",
        status = "Running",
        environment = app.Environment.EnvironmentName
    })).AllowAnonymous();


// --------------------
// Start + Stop logging
// --------------------
SerilogExtensions.LogApplicationStart();
try
{
    app.Run();
}
finally
{
    SerilogExtensions.LogApplicationStop();
}

// Exposes the implicit Program class to the integration tests (WebApplicationFactory<Program>).
public partial class Program { }
