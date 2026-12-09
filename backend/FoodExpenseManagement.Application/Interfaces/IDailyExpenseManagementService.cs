using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.DailyExpenses;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IDailyExpenseManagementService
{
    Task<ManagementResult<DailyExpenseResponse>> CreateAsync(
        CreateDailyExpenseRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<DailyExpenseResponse>>> GetPageAsync(
        int periodId,
        int pageNumber,
        int pageSize,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<DailyExpenseResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<DailyExpenseResponse>> UpdateAsync(
        long id,
        UpdateDailyExpenseRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
