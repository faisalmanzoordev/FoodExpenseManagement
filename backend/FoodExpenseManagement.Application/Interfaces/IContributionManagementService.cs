using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Contributions;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IContributionManagementService
{
    Task<ManagementResult<ContributionResponse>> CreateAsync(
        CreateContributionRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<ContributionResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ContributionResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<ContributionResponse>>> GetMemberPageAsync(
        int actorUserId,
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ContributionResponse>> GetMemberByIdAsync(
        int actorUserId,
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<ContributionResponse>> UpdateAsync(
        long id,
        UpdateContributionRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
