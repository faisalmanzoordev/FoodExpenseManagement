using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace FoodExpenseManagement.Infrastructure.Services
{
    public sealed class MemberManagementService : IMemberManagementService
    {
        private readonly ApplicationDbContext _dbContext;

        public MemberManagementService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ManagementResult<MemberResponse>> CreateAsync(
            CreateMemberRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var fullName = request.FullName?.Trim();
            var validationMessage = ValidateMemberFields(
                fullName,
                request.JoinedDate,
                request.LeftDate);

            if (validationMessage is not null)
            {
                return ManagementResult<MemberResponse>.Failure(
                    ManagementErrorCode.Validation,
                    validationMessage);
            }

            var member = new Member
            {
                FullName = fullName!,
                JoinedDate = request.JoinedDate,
                LeftDate = request.LeftDate,
                IsActive = request.IsActive ?? true
            };

            await using var transaction = await _dbContext.Database
                .BeginTransactionAsync(cancellationToken);

            _dbContext.Members.Add(member);
            await _dbContext.SaveChangesAsync(cancellationToken);

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(Member),
                member.Id,
                "Created",
                oldValues: null,
                newValues: new
                {
                    member.Id,
                    member.FullName,
                    member.JoinedDate,
                    member.LeftDate,
                    member.IsActive
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ManagementResult<MemberResponse>.Success(ToResponse(member));
        }

        public async Task<PagedResult<MemberResponse>> GetPageAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var totalCount = await _dbContext.Members
                .AsNoTracking()
                .CountAsync(cancellationToken);

            var members = await _dbContext.Members
                .AsNoTracking()
                .OrderBy(member => member.FullName)
                .ThenBy(member => member.Id)
                .Skip(checked((pageNumber - 1) * pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<MemberResponse>(
                members.Select(ToResponse).ToArray(),
                pageNumber,
                pageSize,
                totalCount);
        }

        public async Task<ManagementResult<MemberResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var member = await _dbContext.Members
                .AsNoTracking()
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            return member is null
                ? ManagementResult<MemberResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "Member was not found.")
                : ManagementResult<MemberResponse>.Success(ToResponse(member));
        }

        public async Task<ManagementResult<MemberResponse>> UpdateAsync(
            int id,
            UpdateMemberRequest request,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var fullName = request.FullName?.Trim();
            var validationMessage = ValidateMemberFields(
                fullName,
                request.JoinedDate,
                request.LeftDate);

            if (validationMessage is not null)
            {
                return ManagementResult<MemberResponse>.Failure(
                    ManagementErrorCode.Validation,
                    validationMessage);
            }

            var member = await _dbContext.Members
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (member is null)
            {
                return ManagementResult<MemberResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "Member was not found.");
            }

            var oldValues = new
            {
                member.FullName,
                member.JoinedDate,
                member.LeftDate
            };

            member.FullName = fullName!;
            member.JoinedDate = request.JoinedDate;
            member.LeftDate = request.LeftDate;
            member.UpdatedAt = DateTime.UtcNow;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(Member),
                member.Id,
                "Updated",
                oldValues,
                new
                {
                    member.FullName,
                    member.JoinedDate,
                    member.LeftDate
                });

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ManagementResult<MemberResponse>.Success(ToResponse(member));
        }

        public async Task<ManagementResult<MemberResponse>> SetStatusAsync(
            int id,
            bool isActive,
            int actorUserId,
            CancellationToken cancellationToken = default)
        {
            var member = await _dbContext.Members
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (member is null)
            {
                return ManagementResult<MemberResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "Member was not found.");
            }

            if (member.IsActive == isActive)
            {
                return ManagementResult<MemberResponse>.Success(ToResponse(member));
            }

            var oldValue = new { member.IsActive };
            member.IsActive = isActive;
            member.UpdatedAt = DateTime.UtcNow;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(Member),
                member.Id,
                isActive ? "Activated" : "Deactivated",
                oldValue,
                new { member.IsActive });

            await _dbContext.SaveChangesAsync(cancellationToken);

            return ManagementResult<MemberResponse>.Success(ToResponse(member));
        }

        private static string? ValidateMemberFields(
            string? fullName,
            DateOnly? joinedDate,
            DateOnly? leftDate)
        {
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 150)
            {
                return "Full name is required and must not exceed 150 characters.";
            }

            if (joinedDate.HasValue &&
                leftDate.HasValue &&
                leftDate.Value < joinedDate.Value)
            {
                return "LeftDate cannot be earlier than JoinedDate.";
            }

            return null;
        }

        private static MemberResponse ToResponse(Member member)
        {
            return new MemberResponse(
                member.Id,
                member.FullName,
                member.IsActive,
                member.JoinedDate,
                member.LeftDate,
                member.CreatedAt,
                member.UpdatedAt);
        }
    }
}
