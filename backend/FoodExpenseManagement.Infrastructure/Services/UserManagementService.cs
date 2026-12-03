using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using FoodExpenseManagement.Application.Interfaces;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Services
{
    public sealed class UserManagementService : IUserManagementService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserManagementService(
            ApplicationDbContext dbContext,
            IPasswordHasher<User> passwordHasher)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
        }

        public async Task<ManagementResult<UserResponse>> CreateAsync(
            CreateUserRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var userName = request.UserName?.Trim();
            var email = request.Email?.Trim();
            var password = request.Password;

            var validationMessage = ValidateUserFields(userName, email);
            if (validationMessage is not null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Validation,
                    validationMessage);
            }

            if (string.IsNullOrEmpty(password) || password.Length < 12 || password.Length > 1024)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Validation,
                    "Password must be between 12 and 1024 characters.");
            }

            if (request.MemberId.HasValue &&
                !await _dbContext.Members.AsNoTracking().AnyAsync(
                    member => member.Id == request.MemberId.Value,
                    cancellationToken))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.InvalidMemberId,
                    "The specified member does not exist.");
            }

            var roleIds = request.RoleIds ?? Array.Empty<int>();
            var roles = await ResolveRolesAsync(roleIds, cancellationToken);
            if (roles is null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.InvalidRoleIds,
                    "One or more role IDs are invalid or duplicated.");
            }

            if (await _dbContext.Users.AsNoTracking().AnyAsync(
                    user => user.Email == email || user.UserName == userName,
                    cancellationToken))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Conflict,
                    "A user with this email address or username already exists.");
            }

            var user = new User
            {
                UserName = userName!,
                Email = email,
                MemberId = request.MemberId,
                IsActive = request.IsActive ?? true,
                PasswordHash = string.Empty
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, password);

            foreach (var role in roles)
            {
                user.UserRoles.Add(new UserRole
                {
                    User = user,
                    RoleId = role.Id
                });
            }

            await using var transaction = await _dbContext.Database
                .BeginTransactionAsync(cancellationToken);

            try
            {
                _dbContext.Users.Add(user);
                await _dbContext.SaveChangesAsync(cancellationToken);

                ManagementAuditLogWriter.Add(
                    _dbContext,
                    actorUserId,
                    nameof(User),
                    user.Id,
                    "Created",
                    oldValues: null,
                    newValues: new
                    {
                        user.Id,
                        user.UserName,
                        user.Email,
                        user.MemberId,
                        user.IsActive,
                        RoleIds = roles.Select(role => role.Id).ToArray()
                    });

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Conflict,
                    "A user with this email address or username already exists.");
            }

            return ManagementResult<UserResponse>.Success(
                ToResponse(user, roles.Select(role => role.Name)));
        }

        public async Task<PagedResult<UserResponse>> GetPageAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var totalCount = await _dbContext.Users
                .AsNoTracking()
                .CountAsync(cancellationToken);

            var users = await _dbContext.Users
                .AsNoTracking()
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .OrderBy(user => user.Id)
                .Skip(checked((pageNumber - 1) * pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<UserResponse>(
            users.Select(user => ToResponse(user)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);
        }

        public async Task<ManagementResult<UserResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .Include(entity => entity.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            return user is null
                ? ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "User was not found.")
                : ManagementResult<UserResponse>.Success(ToResponse(user));
        }

        public async Task<ManagementResult<UserResponse>> UpdateAsync(
            int id,
            UpdateUserRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var userName = request.UserName?.Trim();
            var email = request.Email?.Trim();

            var validationMessage = ValidateUserFields(userName, email);
            if (validationMessage is not null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Validation,
                    validationMessage);
            }

            var user = await _dbContext.Users
                .Include(entity => entity.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (user is null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "User was not found.");
            }

            if (request.MemberId.HasValue &&
                !await _dbContext.Members.AsNoTracking().AnyAsync(
                    member => member.Id == request.MemberId.Value,
                    cancellationToken))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.InvalidMemberId,
                    "The specified member does not exist.");
            }

            if (await _dbContext.Users.AsNoTracking().AnyAsync(
                    other => other.Id != id &&
                             (other.Email == email || other.UserName == userName),
                    cancellationToken))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Conflict,
                    "A user with this email address or username already exists.");
            }

            var oldValues = new
            {
                user.UserName,
                user.Email,
                user.MemberId
            };

            user.UserName = userName!;
            user.Email = email;
            user.MemberId = request.MemberId;
            user.UpdatedAt = DateTime.UtcNow;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(User),
                user.Id,
                "Updated",
                oldValues,
                new
                {
                    user.UserName,
                    user.Email,
                    user.MemberId
                });

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.Conflict,
                    "A user with this email address or username already exists.");
            }

            return ManagementResult<UserResponse>.Success(ToResponse(user));
        }

        public async Task<ManagementResult<UserResponse>> SetStatusAsync(
            int id,
            bool isActive,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .Include(entity => entity.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (user is null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "User was not found.");
            }

            if (user.IsActive == isActive)
            {
                return ManagementResult<UserResponse>.Success(ToResponse(user));
            }

            var oldValue = new { user.IsActive };
            user.IsActive = isActive;
            user.UpdatedAt = DateTime.UtcNow;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(User),
                user.Id,
                isActive ? "Activated" : "Deactivated",
                oldValue,
                new { user.IsActive });

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ManagementResult<UserResponse>.Success(ToResponse(user));
        }

        public async Task<ManagementResult<UserResponse>> SetRolesAsync(
            int id,
            int[]? roleIds,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .Include(entity => entity.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (user is null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "User was not found.");
            }

            var requestedRoleIds = roleIds ?? Array.Empty<int>();
            var roles = await ResolveRolesAsync(requestedRoleIds, cancellationToken);

            if (roles is null)
            {
                return ManagementResult<UserResponse>.Failure(
                    ManagementErrorCode.InvalidRoleIds,
                    "One or more role IDs are invalid or duplicated.");
            }

            var oldRoleIds = user.UserRoles
                .Select(userRole => userRole.RoleId)
                .OrderBy(roleId => roleId)
                .ToArray();

            var newRoleIds = roles
                .Select(role => role.Id)
                .OrderBy(roleId => roleId)
                .ToArray();

            if (oldRoleIds.SequenceEqual(newRoleIds))
            {
                return ManagementResult<UserResponse>.Success(ToResponse(user));
            }

            var oldRoleNames = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .OrderBy(roleName => roleName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            _dbContext.UserRoles.RemoveRange(user.UserRoles.ToArray());
            user.UserRoles.Clear();

            foreach (var role in roles)
            {
                _dbContext.UserRoles.Add(new UserRole
                {
                    User = user,
                    RoleId = role.Id,
                    AssignedAt = DateTime.UtcNow
                });
            }

            user.UpdatedAt = DateTime.UtcNow;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(User),
                user.Id,
                "RolesUpdated",
                new { RoleIds = oldRoleIds, RoleNames = oldRoleNames },
                new
                {
                    RoleIds = newRoleIds,
                    RoleNames = roles.Select(role => role.Name).ToArray()
                });

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ManagementResult<UserResponse>.Success(
                ToResponse(user, roles.Select(role => role.Name)));
        }

        private async Task<List<Role>?> ResolveRolesAsync(
            int[] roleIds,
            CancellationToken cancellationToken)
        {
            if (roleIds.Any(roleId => roleId <= 0) ||
                roleIds.Distinct().Count() != roleIds.Length)
            {
                return null;
            }

            var roles = await _dbContext.Roles
                .AsNoTracking()
                .Where(role => roleIds.Contains(role.Id))
                .ToListAsync(cancellationToken);

            return roles.Count == roleIds.Length ? roles : null;
        }

        private static string? ValidateUserFields(string? userName, string? email)
        {
            if (string.IsNullOrWhiteSpace(userName) || userName.Length > 100)
            {
                return "Username is required and must not exceed 100 characters.";
            }

            if (string.IsNullOrWhiteSpace(email) ||
                email.Length > 150 ||
                !new EmailAddressAttribute().IsValid(email))
            {
                return "A valid email address of at most 150 characters is required.";
            }

            return null;
        }

        private static UserResponse ToResponse(
            User user,
            IEnumerable<string>? roleNames = null)
        {
            var roles = (roleNames ?? user.UserRoles.Select(userRole => userRole.Role.Name))
                .OrderBy(roleName => roleName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return new UserResponse(
                user.Id,
                user.UserName,
                user.Email,
                user.MemberId,
                user.IsActive,
                user.CreatedAt,
                user.UpdatedAt,
                roles);
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   sqlException.Number is 2601 or 2627;
        }
    }
}
