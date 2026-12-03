using FoodExpenseManagement.Application.DTOs.Management;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.Interfaces
{
    public interface IMemberManagementService
    {
        Task<ManagementResult<MemberResponse>> CreateAsync(
            CreateMemberRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<MemberResponse>> GetPageAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<MemberResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<MemberResponse>> UpdateAsync(
            int id,
            UpdateMemberRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<MemberResponse>> SetStatusAsync(
            int id,
            bool isActive,
            int actorUserId,
            CancellationToken cancellationToken = default);
    }
}
