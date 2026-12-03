using FoodExpenseManagement.API.Endpoints;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Infrastructure;
using FoodExpenseManagement.Infrastructure.Persistence;
using FoodExpenseManagement.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Globalization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(
        JwtBearerDefaults.AuthenticationScheme,
        new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the raw JWT access token. Swagger UI sends it as an Authorization: Bearer token."
        });

    options.OperationFilter<JwtBearerSecurityRequirementsOperationFilter>();
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not configured.");

var accessTokenMinutes = int.TryParse(
    builder.Configuration["Jwt:AccessTokenMinutes"],
    NumberStyles.Integer,
    CultureInfo.InvariantCulture,
    out var configuredAccessTokenMinutes)
    ? configuredAccessTokenMinutes
    : 0;

var jwtSettings = new JwtSettings
{
    Issuer = builder.Configuration["Jwt:Issuer"] ?? string.Empty,
    Audience = builder.Configuration["Jwt:Audience"] ?? string.Empty,
    SigningKey = builder.Configuration["Jwt:SigningKey"] ?? string.Empty,
    AccessTokenMinutes = accessTokenMinutes
};

jwtSettings.Validate();

builder.Services.AddInfrastructure(connectionString, jwtSettings);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                jwtSettings.GetSigningKeyBytes()),

            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            NameClaimType = "name",
            RoleClaimType = "role",
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirst("sub")?.Value;

                if (!int.TryParse(
                        subject,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var userId))
                {
                    context.Fail("Invalid token subject.");
                    return;
                }

                // Existing tokens stop working when the user's account is deactivated.
                var dbContext = context.HttpContext.RequestServices
                    .GetRequiredService<ApplicationDbContext>();

                var isActive = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(
                        user => user.Id == userId && user.IsActive,
                        context.HttpContext.RequestAborted);

                if (!isActive)
                {
                    context.Fail("User is inactive or no longer exists.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        AuthorizationPolicies.AdminOnly,
        policy => policy.RequireRole("Admin"));

    options.AddPolicy(
        AuthorizationPolicies.AdminOrTreasurer,
        policy => policy.RequireRole("Admin", "Treasurer"));

    options.AddPolicy(
        AuthorizationPolicies.MemberOnly,
        policy => policy.RequireRole("Member"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(
        AuthorizationPolicies.LoginRateLimit,
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Too many login attempts. Try again later." },
            cancellationToken);
    };
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsJsonAsync(new
        {
            title = "An unexpected server error occurred.",
            status = StatusCodes.Status500InternalServerError,
            traceId = context.TraceIdentifier
        });
    });
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthenticationEndpoints();
app.MapUserEndpoints();
app.MapMemberEndpoints();

app.MapGet(
        "/api/database/connectivity",
        CheckDatabaseConnectivityAsync)
    .AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapGet(
            "/api/authorization-checks/admin",
            () => Results.Ok(new { authorized = true }))
        .RequireAuthorization(AuthorizationPolicies.AdminOnly);

    app.MapGet(
            "/api/authorization-checks/admin-or-treasurer",
            () => Results.Ok(new { authorized = true }))
        .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer);

    app.MapGet(
            "/api/authorization-checks/member",
            () => Results.Ok(new { authorized = true }))
        .RequireAuthorization(AuthorizationPolicies.MemberOnly);

    app.MapAccountingPeriodEndpoints();
}

app.Run();

static async Task<IResult> CheckDatabaseConnectivityAsync(
    ApplicationDbContext dbContext,
    CancellationToken cancellationToken)
{
    var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

    if (canConnect)
    {
        return Results.Ok(new { status = "Connected" });
    }

    return Results.Problem(
        title: "Database connection failed.",
        detail: "The application could not connect to the configured database.",
        statusCode: StatusCodes.Status503ServiceUnavailable);
}

public partial class Program
{
}
