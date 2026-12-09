using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Settlements;
using FoodExpenseManagement.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class SettlementEndpointExtensions
{
    public static IEndpointRouteBuilder MapSettlementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var managementGroup = endpoints.MapGroup("/api/settlements")
            .WithTags("Settlements")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer);

        managementGroup.MapPost("", CreateSettlementAsync)
            .WithName("CreateSettlement")
            .Produces<SettlementResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        managementGroup.MapGet("", GetSettlementsAsync)
            .WithName("GetSettlements")
            .Produces<PagedResult<SettlementResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        managementGroup.MapGet("/{id:long}", GetSettlementByIdAsync)
            .WithName("GetSettlementById")
            .Produces<SettlementResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        managementGroup.MapPut("/{id:long}", UpdateSettlementAsync)
            .WithName("UpdateSettlement")
            .Produces<SettlementResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        var memberGroup = endpoints.MapGroup("/api/settlements/mine")
            .WithTags("My Settlements")
            .RequireAuthorization(AuthorizationPolicies.MemberOnly);

        memberGroup.MapGet("", GetMySettlementsAsync)
            .WithName("GetMySettlements")
            .Produces<PagedResult<SettlementResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        memberGroup.MapGet("/{id:long}", GetMySettlementByIdAsync)
            .WithName("GetMySettlementById")
            .Produces<SettlementResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> CreateSettlementAsync(
        CreateSettlementRequest request,
        ClaimsPrincipal principal,
        ISettlementManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAsync(request, actorUserId, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/settlements/{result.Value!.Id}", result.Value)
            : MapFailure(result);
    }

    private static async Task<IResult> GetSettlementsAsync(
        ISettlementManagementService service,
        int? periodId = null,
        int? memberId = null,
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
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetSettlementByIdAsync(
        long id,
        ISettlementManagementService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> UpdateSettlementAsync(
        long id,
        UpdateSettlementRequest request,
        ClaimsPrincipal principal,
        ISettlementManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.UpdateAsync(id, request, actorUserId, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetMySettlementsAsync(
        ClaimsPrincipal principal,
        ISettlementManagementService service,
        int? periodId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        if (!IsValidPage(pageNumber, pageSize))
        {
            return InvalidPage();
        }

        var result = await service.GetMemberPageAsync(
            actorUserId,
            periodId,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetMySettlementByIdAsync(
        long id,
        ClaimsPrincipal principal,
        ISettlementManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.GetMemberByIdAsync(actorUserId, id, cancellationToken);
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
            ManagementErrorCode.Forbidden => Results.Json(
                new { message },
                statusCode: StatusCodes.Status403Forbidden),
            _ => Results.Problem(
                title: "The request could not be completed.",
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
