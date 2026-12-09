using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Accounting;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IAccountingCalculationService
{
    Task<ManagementResult<PeriodAccountingSummaryResponse>> GetPeriodSummaryAsync(
        int periodId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<MemberAccountingResponse>> GetMyPeriodAccountingAsync(
        int periodId,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
