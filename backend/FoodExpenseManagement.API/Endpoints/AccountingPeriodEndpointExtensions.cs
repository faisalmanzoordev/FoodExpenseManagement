using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.AccountingPeriods;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class AccountingPeriodEndpointExtensions
{
    public static IEndpointRouteBuilder MapAccountingPeriodEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/accounting-periods")
            .WithTags("Accounting Periods");

        group.MapPost("", CreateAccountingPeriodAsync)
            .WithName("CreateAccountingPeriod")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .Produces<AccountingPeriodDetailResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("", GetAccountingPeriodsAsync)
            .WithName("GetAccountingPeriods")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer)
            .Produces<PagedResult<AccountingPeriodSummaryResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:int}", GetAccountingPeriodByIdAsync)
            .WithName("GetAccountingPeriodById")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer)
            .Produces<AccountingPeriodDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", UpdateDraftAccountingPeriodAsync)
            .WithName("UpdateDraftAccountingPeriod")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .Produces<AccountingPeriodDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/open", OpenAccountingPeriodAsync)
            .WithName("OpenAccountingPeriod")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .Produces<AccountingPeriodDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/close", CloseAccountingPeriodAsync)
            .WithName("CloseAccountingPeriod")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .Produces<AccountingPeriodDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> CreateAccountingPeriodAsync(
        CreateAccountingPeriodRequest request,
        ClaimsPrincipal principal,
        IAccountingPeriodManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAsync(request, actorUserId, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/accounting-periods/{result.Value!.Id}", result.Value)
            : MapFailure(result);
    }

    private static async Task<IResult> GetAccountingPeriodsAsync(
        IAccountingPeriodManagementService service,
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

    private static async Task<IResult> GetAccountingPeriodByIdAsync(
        int id,
        IAccountingPeriodManagementService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> UpdateDraftAccountingPeriodAsync(
        int id,
        UpdateAccountingPeriodRequest request,
        ClaimsPrincipal principal,
        IAccountingPeriodManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.UpdateDraftAsync(
            id,
            request,
            actorUserId,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> OpenAccountingPeriodAsync(
        int id,
        ClaimsPrincipal principal,
        IAccountingPeriodManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.OpenAsync(id, actorUserId, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> CloseAccountingPeriodAsync(
        int id,
        ClaimsPrincipal principal,
        IAccountingPeriodManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.CloseAsync(id, actorUserId, cancellationToken);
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
            ManagementErrorCode.Validation => Results.Json(
                new { message },
                statusCode: StatusCodes.Status400BadRequest),
            _ => Results.Problem(
                title: "The request could not be completed.",
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
