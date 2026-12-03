using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Application.DTOs.Management
{
    public enum ManagementErrorCode
    {
        None = 0,
        Validation = 1,
        NotFound = 2,
        Conflict = 3,
        InvalidRoleIds = 4,
        InvalidMemberId = 5
    }

    public sealed record ManagementResult<T>(
        T? Value,
        ManagementErrorCode ErrorCode,
        string? Message)
        where T : class
    {
        public bool Succeeded => ErrorCode == ManagementErrorCode.None;

        public static ManagementResult<T> Success(T value) =>
            new(value, ManagementErrorCode.None, null);

        public static ManagementResult<T> Failure(
            ManagementErrorCode errorCode,
            string message) =>
            new(null, errorCode, message);
    }

    public sealed record PagedResult<T>(
        IReadOnlyList<T> Items,
        int PageNumber,
        int PageSize,
        int TotalCount)
    {
        public int TotalPages =>
            PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public sealed class CreateUserRequest
    {
        public string? UserName { get; init; }
        public string? Email { get; init; }
        public string? Password { get; init; }
        public int? MemberId { get; init; }
        public int[]? RoleIds { get; init; } = Array.Empty<int>();
        public bool? IsActive { get; init; }
    }

    public sealed class UpdateUserRequest
    {
        public string? UserName { get; init; }
        public string? Email { get; init; }
        public int? MemberId { get; init; }
    }

    public sealed class SetActiveStatusRequest
    {
        public bool? IsActive { get; init; }
    }

    public sealed class UpdateUserRolesRequest
    {
        public int[]? RoleIds { get; init; }
    }

    public sealed record UserResponse(
        int Id,
        string UserName,
        string? Email,
        int? MemberId,
        bool IsActive,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        IReadOnlyList<string> Roles);

    public sealed class CreateMemberRequest
    {
        public string? FullName { get; init; }
        public DateOnly? JoinedDate { get; init; }
        public DateOnly? LeftDate { get; init; }
        public bool? IsActive { get; init; }
    }

    public sealed class UpdateMemberRequest
    {
        public string? FullName { get; init; }
        public DateOnly? JoinedDate { get; init; }
        public DateOnly? LeftDate { get; init; }
    }

    public sealed record MemberResponse(
        int Id,
        string FullName,
        bool IsActive,
        DateOnly? JoinedDate,
        DateOnly? LeftDate,
        DateTime CreatedAt,
        DateTime? UpdatedAt);
}
