using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Application.DTOs.Management;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class AccountingCalculationEndpointExtensions
{
    public static IEndpointRouteBuilder MapAccountingCalculationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/accounting-periods/{periodId:int}/accounting")
            .WithTags("Accounting Calculations");

        group.MapGet("", GetPeriodSummaryAsync)
            .WithName("GetPeriodAccountingSummary")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer)
            .Produces<PeriodAccountingSummaryResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/me", GetMyPeriodAccountingAsync)
            .WithName("GetMyPeriodAccounting")
            .RequireAuthorization(AuthorizationPolicies.MemberOnly)
            .Produces<MemberAccountingResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> GetPeriodSummaryAsync(
        int periodId,
        IAccountingCalculationService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetPeriodSummaryAsync(periodId, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetMyPeriodAccountingAsync(
        int periodId,
        ClaimsPrincipal principal,
        IAccountingCalculationService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.GetMyPeriodAccountingAsync(
            periodId,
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
            ManagementErrorCode.Forbidden => Results.Json(
                new { message },
                statusCode: StatusCodes.Status403Forbidden),
            _ => Results.Problem(
                title: "The request could not be completed.",
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
