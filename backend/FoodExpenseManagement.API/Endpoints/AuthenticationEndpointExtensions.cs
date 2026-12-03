using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Authentication;
using FoodExpenseManagement.Application.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;

namespace FoodExpenseManagement.API.Endpoints
{
    public static class AuthenticationEndpointExtensions
    {
        public static IEndpointRouteBuilder MapAuthenticationEndpoints(
            this IEndpointRouteBuilder endpoints)
        {
            var authGroup = endpoints.MapGroup("/api/auth");

            authGroup.MapPost("/login", LoginAsync)
                .AllowAnonymous()
                .RequireRateLimiting(AuthorizationPolicies.LoginRateLimit);

            authGroup.MapGet("/me", GetCurrentUserProfileAsync)
                .RequireAuthorization();

            return endpoints;
        }

        private static async Task<IResult> LoginAsync(
            LoginRequest request,
            IAuthenticationService authenticationService,
            CancellationToken cancellationToken)
        {
            var email = request.Email?.Trim();
            var password = request.Password;

            if (string.IsNullOrWhiteSpace(email) ||
                email.Length > 150 ||
                !new EmailAddressAttribute().IsValid(email) ||
                string.IsNullOrEmpty(password) ||
                password.Length > 1024)
            {
                return Results.BadRequest(new
                {
                    message = "A valid email and password are required."
                });
            }

            var loginResponse = await authenticationService.LoginAsync(
                email,
                password,
                cancellationToken);

            if (loginResponse is null)
            {
                // Same response for unknown email, inactive account, or bad password.
                return Results.Json(
                    new { message = "Invalid email or password." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            return Results.Ok(loginResponse);
        }

        private static async Task<IResult> GetCurrentUserProfileAsync(
            ClaimsPrincipal principal,
            IAuthenticationService authenticationService,
            CancellationToken cancellationToken)
        {
            var subject = principal.FindFirst("sub")?.Value;

            if (!int.TryParse(
                    subject,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var userId))
            {
                return Results.Unauthorized();
            }

            var profile = await authenticationService.GetProfileAsync(
                userId,
                cancellationToken);

            return profile is null
                ? Results.Unauthorized()
                : Results.Ok(profile);
        }
    }
}
