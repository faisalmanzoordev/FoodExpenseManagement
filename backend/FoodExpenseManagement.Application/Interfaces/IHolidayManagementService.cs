using System;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Holidays;
using FoodExpenseManagement.Application.DTOs.Management;

namespace FoodExpenseManagement.Application.Interfaces;

public interface IHolidayManagementService
{
    Task<ManagementResult<HolidayResponse>> CreateAsync(
        CreateHolidayRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<PagedResult<HolidayResponse>>> GetPageAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<HolidayResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<HolidayResponse>> UpdateAsync(
        int id,
        UpdateHolidayRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ManagementResult<HolidayDeletedResponse>> DeleteAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
