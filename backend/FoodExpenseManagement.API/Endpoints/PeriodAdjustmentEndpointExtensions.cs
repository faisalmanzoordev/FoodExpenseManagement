using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.PeriodAdjustments;
using FoodExpenseManagement.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class PeriodAdjustmentEndpointExtensions
{
    public static IEndpointRouteBuilder MapPeriodAdjustmentEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/period-adjustments")
            .WithTags("Period Adjustments")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer);

        group.MapPost("", CreatePeriodAdjustmentAsync)
            .WithName("CreatePeriodAdjustment")
            .Produces<PeriodAdjustmentResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("", GetPeriodAdjustmentsAsync)
            .WithName("GetPeriodAdjustments")
            .Produces<PagedResult<PeriodAdjustmentResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:long}", GetPeriodAdjustmentByIdAsync)
            .WithName("GetPeriodAdjustmentById")
            .Produces<PeriodAdjustmentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{id:long}", UpdatePeriodAdjustmentAsync)
            .WithName("UpdatePeriodAdjustment")
            .Produces<PeriodAdjustmentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> CreatePeriodAdjustmentAsync(
        CreatePeriodAdjustmentRequest request,
        ClaimsPrincipal principal,
        IPeriodAdjustmentManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAsync(request, actorUserId, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/period-adjustments/{result.Value!.Id}", result.Value)
            : MapFailure(result);
    }

    private static async Task<IResult> GetPeriodAdjustmentsAsync(
        IPeriodAdjustmentManagementService service,
        int? periodId = null,
        int? memberId = null,
        string? type = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPage(pageNumber, pageSize))
        {
            return InvalidPage();
        }

        var result = await service.GetPageAsync(
            periodId,
            memberId,
            type,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetPeriodAdjustmentByIdAsync(
        long id,
        IPeriodAdjustmentManagementService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> UpdatePeriodAdjustmentAsync(
        long id,
        UpdatePeriodAdjustmentRequest request,
        ClaimsPrincipal principal,
        IPeriodAdjustmentManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.UpdateAsync(id, request, actorUserId, cancellationToken);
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

    private static IResult InvalidPage() => Results.BadRequest(new
    {
        message = "pageNumber must be positive and pageSize must be between 1 and 100."
    });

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
