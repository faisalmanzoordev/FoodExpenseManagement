using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using System.Globalization;
using System.Security.Claims;

namespace FoodExpenseManagement.API.Endpoints
{
    public static class UserEndpointExtensions
    {
        public static IEndpointRouteBuilder MapUserEndpoints(
            this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup("/api/users")
                .WithTags("Users")
                .RequireAuthorization(AuthorizationPolicies.AdminOnly);

            group.MapPost("", CreateUserAsync)
                .WithName("CreateUser")
                .Produces<UserResponse>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status409Conflict);

            group.MapGet("", GetUsersAsync)
                .WithName("GetUsers")
                .Produces<PagedResult<UserResponse>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden);

            group.MapGet("/{id:int}", GetUserByIdAsync)
                .WithName("GetUserById")
                .Produces<UserResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound);

            group.MapPut("/{id:int}", UpdateUserAsync)
                .WithName("UpdateUser")
                .Produces<UserResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict);

            group.MapPatch("/{id:int}/status", SetUserStatusAsync)
                .WithName("SetUserStatus")
                .Produces<UserResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound);

            group.MapPut("/{id:int}/roles", SetUserRolesAsync)
                .WithName("SetUserRoles")
                .Produces<UserResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound);

            return endpoints;
        }

        private static async Task<IResult> CreateUserAsync(
            CreateUserRequest request,
            ClaimsPrincipal principal,
            IUserManagementService service,
            CancellationToken cancellationToken)
        {
            if (!TryGetActorId(principal, out var actorUserId))
            {
                return Results.Unauthorized();
            }

            var result = await service.CreateAsync(request, actorUserId, cancellationToken);

            return result.Succeeded
                ? Results.Created($"/api/users/{result.Value!.Id}", result.Value)
                : MapFailure(result);
        }

        private static async Task<IResult> GetUsersAsync(
            IUserManagementService service,
            int pageNumber = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (!IsValidPage(pageNumber, pageSize))
            {
                return Results.BadRequest(new
                {
                    message = "pageNumber must be positive and pageSize must be between 1 and 100."
                });
            }

            var result = await service.GetPageAsync(pageNumber, pageSize, cancellationToken);
            return Results.Ok(result);
        }

        private static async Task<IResult> GetUserByIdAsync(
            int id,
            IUserManagementService service,
            CancellationToken cancellationToken)
        {
            var result = await service.GetByIdAsync(id, cancellationToken);
            return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
        }

        private static async Task<IResult> UpdateUserAsync(
            int id,
            UpdateUserRequest request,
            ClaimsPrincipal principal,
            IUserManagementService service,
            CancellationToken cancellationToken)
        {
            if (!TryGetActorId(principal, out var actorUserId))
            {
                return Results.Unauthorized();
            }

            var result = await service.UpdateAsync(
                id,
                request,
                actorUserId,
                cancellationToken);

            return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
        }

        private static async Task<IResult> SetUserStatusAsync(
            int id,
            SetActiveStatusRequest request,
            ClaimsPrincipal principal,
            IUserManagementService service,
            CancellationToken cancellationToken)
        {
            if (!request.IsActive.HasValue)
            {
                return Results.BadRequest(new { message = "IsActive is required." });
            }

            if (!TryGetActorId(principal, out var actorUserId))
            {
                return Results.Unauthorized();
            }

            var result = await service.SetStatusAsync(
                id,
                request.IsActive.Value,
                actorUserId,
                cancellationToken);

            return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
        }

        private static async Task<IResult> SetUserRolesAsync(
            int id,
            UpdateUserRolesRequest request,
            ClaimsPrincipal principal,
            IUserManagementService service,
            CancellationToken cancellationToken)
        {
            if (request.RoleIds is null)
            {
                return Results.BadRequest(new { message = "RoleIds is required." });
            }

            if (!TryGetActorId(principal, out var actorUserId))
            {
                return Results.Unauthorized();
            }

            var result = await service.SetRolesAsync(
                id,
                request.RoleIds,
                actorUserId,
                cancellationToken);

            return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
        }

        private static bool TryGetActorId(ClaimsPrincipal principal, out int actorUserId)
        {
            var subject = principal.FindFirst("sub")?.Value;
            return int.TryParse(
                subject,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out actorUserId);
        }

        private static bool IsValidPage(int pageNumber, int pageSize)
        {
            return pageNumber >= 1 &&
                   pageSize >= 1 &&
                   pageSize <= 100 &&
                   (long)(pageNumber - 1) * pageSize <= int.MaxValue;
        }

        private static IResult MapFailure<T>(ManagementResult<T> result)
            where T : class
        {
            var message = result.Message ?? "The request could not be completed.";

            return result.ErrorCode switch
            {
                ManagementErrorCode.NotFound => Results.Json(
                    new { message },
                    statusCode: StatusCodes.Status404NotFound),
                ManagementErrorCode.Conflict => Results.Json(
                    new { message },
                    statusCode: StatusCodes.Status409Conflict),
                ManagementErrorCode.Validation or
                ManagementErrorCode.InvalidRoleIds or
                ManagementErrorCode.InvalidMemberId => Results.Json(
                    new { message },
                    statusCode: StatusCodes.Status400BadRequest),
                _ => Results.Problem(
                    title: "The request could not be completed.",
                    statusCode: StatusCodes.Status500InternalServerError)
            };
        }
    }
}
