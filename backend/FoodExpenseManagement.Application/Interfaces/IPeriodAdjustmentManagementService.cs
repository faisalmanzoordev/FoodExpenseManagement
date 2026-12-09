using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.PeriodAdjustments;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IPeriodAdjustmentManagementService
{
    Task<ManagementResult<PeriodAdjustmentResponse>> CreateAsync(
        CreatePeriodAdjustmentRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<PeriodAdjustmentResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        string? type,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PeriodAdjustmentResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PeriodAdjustmentResponse>> UpdateAsync(
        long id,
        UpdatePeriodAdjustmentRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
