using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.DTOs.Settlements;

namespace FoodExpenseManagement.Application.Interfaces;

public interface ISettlementManagementService
{
    Task<ManagementResult<SettlementResponse>> CreateAsync(
        CreateSettlementRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<SettlementResponse>>> GetPageAsync(
        int? periodId,
        int? memberId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<SettlementResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<SettlementResponse>>> GetMemberPageAsync(
        int actorUserId,
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<SettlementResponse>> GetMemberByIdAsync(
        int actorUserId,
        long id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<SettlementResponse>> UpdateAsync(
        long id,
        UpdateSettlementRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
