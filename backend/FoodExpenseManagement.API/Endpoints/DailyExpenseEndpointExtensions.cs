using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.DailyExpenses;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class DailyExpenseEndpointExtensions
{
    public static IEndpointRouteBuilder MapDailyExpenseEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/daily-expenses")
            .WithTags("Daily Expenses")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer);

        group.MapPost("", CreateDailyExpenseAsync)
            .WithName("CreateDailyExpense")
            .Produces<DailyExpenseResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("", GetDailyExpensesAsync)
            .WithName("GetDailyExpenses")
            .Produces<PagedResult<DailyExpenseResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:long}", GetDailyExpenseByIdAsync)
            .WithName("GetDailyExpenseById")
            .Produces<DailyExpenseResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{id:long}", UpdateDailyExpenseAsync)
            .WithName("UpdateDailyExpense")
            .Produces<DailyExpenseResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> CreateDailyExpenseAsync(
        CreateDailyExpenseRequest request,
        ClaimsPrincipal principal,
        IDailyExpenseManagementService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAsync(request, actorUserId, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/daily-expenses/{result.Value!.Id}", result.Value)
            : MapFailure(result);
    }

    private static async Task<IResult> GetDailyExpensesAsync(
        IDailyExpenseManagementService service,
        int? periodId = null,
        int pageNumber = 1,
        int pageSize = 20,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (!periodId.HasValue || periodId.Value <= 0)
        {
            return Results.BadRequest(new { message = "periodId is required and must be positive." });
        }

        if (!IsValidPage(pageNumber, pageSize))
        {
            return Results.BadRequest(new
            {
                message = "pageNumber must be positive and pageSize must be between 1 and 100."
            });
        }

        var result = await service.GetPageAsync(
            periodId.Value,
            pageNumber,
            pageSize,
            fromDate,
            toDate,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> GetDailyExpenseByIdAsync(
        long id,
        IDailyExpenseManagementService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> UpdateDailyExpenseAsync(
        long id,
        UpdateDailyExpenseRequest request,
        ClaimsPrincipal principal,
        IDailyExpenseManagementService service,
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
