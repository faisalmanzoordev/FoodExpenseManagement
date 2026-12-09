using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.API.Security;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Reports;
using FoodExpenseManagement.Application.DTOs.Settlements;
using FoodExpenseManagement.Application.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FoodExpenseManagement.API.Endpoints;

public static class ReportsEndpointExtensions
{
    public static IEndpointRouteBuilder MapReportsEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/reports")
            .WithTags("Reports")
            .RequireAuthorization(AuthorizationPolicies.AdminOrTreasurer);

        group.MapGet("/period-summary/{periodId:int}", GetPeriodSummaryAsync)
            .WithName("GetPeriodFinancialReport")
            .Produces<PeriodAccountingSummaryResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/period-summary/{periodId:int}/export", ExportPeriodSummaryAsync)
            .WithName("ExportPeriodFinancialReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/member-balances", GetMemberFinancialReportAsync)
            .WithName("GetMemberFinancialReport")
            .Produces<PagedResult<MemberFinancialReportRow>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/member-balances/export", ExportMemberFinancialReportAsync)
            .WithName("ExportMemberFinancialReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/daily-expenses", GetDailyExpenseReportAsync)
            .WithName("GetDailyExpenseReport")
            .Produces<PagedResult<DailyExpenseReportRow>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/daily-expenses/export", ExportDailyExpenseReportAsync)
            .WithName("ExportDailyExpenseReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/contributions", GetContributionHistoryAsync)
            .WithName("GetContributionHistoryReport")
            .Produces<PagedResult<ContributionHistoryReportRow>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/contributions/export", ExportContributionHistoryAsync)
            .WithName("ExportContributionHistoryReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/adjustments", GetAdjustmentReportAsync)
            .WithName("GetAdjustmentReport")
            .Produces<PagedResult<AdjustmentReportRow>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/adjustments/export", ExportAdjustmentReportAsync)
            .WithName("ExportAdjustmentReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/settlements", GetSettlementReportAsync)
            .WithName("GetSettlementReport")
            .Produces<PagedResult<SettlementResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/settlements/export", ExportSettlementReportAsync)
            .WithName("ExportSettlementReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/group-summary", GetGroupFinancialSummaryAsync)
            .WithName("GetGroupFinancialSummary")
            .Produces<OverallGroupFinancialSummaryResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/group-summary/export", ExportGroupFinancialSummaryAsync)
            .WithName("ExportGroupFinancialSummary")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

        var memberGroup = endpoints.MapGroup("/api/reports/me")
            .WithTags("My Reports")
            .RequireAuthorization(AuthorizationPolicies.MemberOnly);

        memberGroup.MapGet("/member-balances/{periodId:int}", GetMyMemberFinancialReportAsync)
            .WithName("GetMyMemberFinancialReport")
            .Produces<MemberFinancialReportRow>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        memberGroup.MapGet("/member-balances/{periodId:int}/export", ExportMyMemberFinancialReportAsync)
            .WithName("ExportMyMemberFinancialReport")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> GetPeriodSummaryAsync(
        int periodId,
        IReportsService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetPeriodSummaryAsync(periodId, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportPeriodSummaryAsync(
        int periodId,
        IReportsService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ExportPeriodSummaryAsync(periodId, cancellationToken);
        return ToFileResult(result);
    }

    private static async Task<IResult> GetMemberFinancialReportAsync(
        int periodId,
        IReportsService service,
        int? memberId = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPage(pageNumber, pageSize))
        {
            return InvalidPage();
        }

        var result = await service.GetMemberFinancialReportAsync(
            periodId,
            memberId,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportMemberFinancialReportAsync(
        int periodId,
        IReportsService service,
        int? memberId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExportMemberFinancialReportAsync(
            periodId,
            memberId,
            cancellationToken);

        return ToFileResult(result);
    }

    private static async Task<IResult> GetDailyExpenseReportAsync(
        IReportsService service,
        int? periodId = null,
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

        var result = await service.GetDailyExpenseReportAsync(
            periodId,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportDailyExpenseReportAsync(
        IReportsService service,
        int? periodId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExportDailyExpenseReportAsync(
            periodId,
            fromDate,
            toDate,
            cancellationToken);

        return ToFileResult(result);
    }

    private static async Task<IResult> GetContributionHistoryAsync(
        IReportsService service,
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

        var result = await service.GetContributionHistoryAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportContributionHistoryAsync(
        IReportsService service,
        int? periodId = null,
        int? memberId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExportContributionHistoryAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            cancellationToken);

        return ToFileResult(result);
    }

    private static async Task<IResult> GetAdjustmentReportAsync(
        IReportsService service,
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

        var result = await service.GetAdjustmentReportAsync(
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

    private static async Task<IResult> ExportAdjustmentReportAsync(
        IReportsService service,
        int? periodId = null,
        int? memberId = null,
        string? type = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExportAdjustmentReportAsync(
            periodId,
            memberId,
            type,
            fromDate,
            toDate,
            cancellationToken);

        return ToFileResult(result);
    }

    private static async Task<IResult> GetSettlementReportAsync(
        IReportsService service,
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

        var result = await service.GetSettlementReportAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportSettlementReportAsync(
        IReportsService service,
        int? periodId = null,
        int? memberId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await service.ExportSettlementReportAsync(
            periodId,
            memberId,
            fromDate,
            toDate,
            cancellationToken);

        return ToFileResult(result);
    }

    private static async Task<IResult> GetGroupFinancialSummaryAsync(
        IReportsService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetGroupFinancialSummaryAsync(cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportGroupFinancialSummaryAsync(
        IReportsService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ExportGroupFinancialSummaryAsync(cancellationToken);
        return ToFileResult(result);
    }

    private static async Task<IResult> GetMyMemberFinancialReportAsync(
        int periodId,
        ClaimsPrincipal principal,
        IReportsService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.GetMyMemberFinancialReportAsync(
            periodId,
            actorUserId,
            cancellationToken);

        return result.Succeeded ? Results.Ok(result.Value) : MapFailure(result);
    }

    private static async Task<IResult> ExportMyMemberFinancialReportAsync(
        int periodId,
        ClaimsPrincipal principal,
        IReportsService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(principal, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var result = await service.ExportMyMemberFinancialReportAsync(
            periodId,
            actorUserId,
            cancellationToken);

        return ToFileResult(result);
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

    private static IResult ToFileResult(ManagementResult<ReportFileResponse> result)
    {
        return result.Succeeded
            ? Results.File(
                result.Value!.Content,
                result.Value.ContentType,
                result.Value.FileName)
            : MapFailure(result);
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