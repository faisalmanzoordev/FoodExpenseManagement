using FoodExpenseManagement.Application.DTOs.Management;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.Interfaces
{
    public interface IUserManagementService
    {
        Task<ManagementResult<UserResponse>> CreateAsync(
            CreateUserRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<UserResponse>> GetPageAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<UserResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<UserResponse>> UpdateAsync(
            int id,
            UpdateUserRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<UserResponse>> SetStatusAsync(
            int id,
            bool isActive,
            int actorUserId,
            CancellationToken cancellationToken = default);

        Task<ManagementResult<UserResponse>> SetRolesAsync(
            int id,
            int[]? roleIds,
            int actorUserId,
            CancellationToken cancellationToken = default);
    }
}
