using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.AccountingPeriods;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IAccountingPeriodManagementService
{
    Task<ManagementResult<AccountingPeriodDetailResponse>> CreateAsync(
        CreateAccountingPeriodRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AccountingPeriodSummaryResponse>> GetPageAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<AccountingPeriodDetailResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<AccountingPeriodDetailResponse>> UpdateDraftAsync(
        int id,
        UpdateAccountingPeriodRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<AccountingPeriodDetailResponse>> OpenAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<AccountingPeriodDetailResponse>> CloseAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
