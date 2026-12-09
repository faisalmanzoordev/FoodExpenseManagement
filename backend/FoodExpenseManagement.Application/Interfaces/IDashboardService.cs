using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Dashboard;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IDashboardService
{
    Task<ManagementResult<AdminDashboardResponse>> GetAdminDashboardAsync(
        CancellationToken cancellationToken = default);

    Task<ManagementResult<MemberDashboardResponse>> GetMemberDashboardAsync(
        int actorUserId,
        CancellationToken cancellationToken = default);
}
