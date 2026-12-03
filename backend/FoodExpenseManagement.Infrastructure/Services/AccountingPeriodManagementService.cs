#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.AccountingPeriods;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class AccountingPeriodManagementService : IAccountingPeriodManagementService
{
    private const byte DraftStatus = 0;
    private const byte OpenStatus = 1;
    private const byte ClosedStatus = 2;
    private const decimal MaximumTotalShareUnits = 999999999.999m;

    private readonly ApplicationDbContext _dbContext;

    public AccountingPeriodManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<AccountingPeriodDetailResponse>> CreateAsync(
        CreateAccountingPeriodRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidatePeriodFields(
            request.Name,
            request.StartDate,
            request.EndDate,
            out var name,
            out var startDate,
            out var endDate);

        if (validationMessage is not null)
        {
            return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            if (await HasOverlappingPeriodAsync(
                    startDate,
                    endDate,
                    excludedPeriodId: null,
                    cancellationToken))
            {
                return Conflict("The requested date range overlaps an existing accounting period.");
            }

            if (await _dbContext.AccountingPeriods
                    .AsNoTracking()
                    .AnyAsync(period => period.Name == name, cancellationToken))
            {
                return Conflict("An accounting period with this name already exists.");
            }

            var period = new AccountingPeriod
            {
                Name = name,
                StartDate = startDate,
                EndDate = endDate,
                Status = DraftStatus,
                TotalShareUnits = 0.000m,
                CreatedBy = actorUserId
            };

            _dbContext.AccountingPeriods.Add(period);
            await _dbContext.SaveChangesAsync(cancellationToken);

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(AccountingPeriod),
                period.Id,
                "Created",
                oldValues: null,
                newValues: new
                {
                    period.Id,
                    period.Name,
                    period.StartDate,
                    period.EndDate,
                    Status = StatusName(period.Status),
                    period.TotalShareUnits
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var created = await GetByIdAsync(period.Id, cancellationToken);
            return created;
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict("An accounting period with this name already exists.");
        }
    }

    public async Task<PagedResult<AccountingPeriodSummaryResponse>> GetPageAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AccountingPeriods.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);

        var periods = await query
            .OrderByDescending(period => period.StartDate)
            .ThenByDescending(period => period.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(period => new
            {
                period.Id,
                period.Name,
                period.StartDate,
                period.EndDate,
                period.Status,
                period.TotalShareUnits,
                SnapshotMemberCount = period.PeriodMemberShares.Count(),
                period.CreatedBy,
                period.CreatedAt,
                period.ClosedBy,
                period.ClosedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AccountingPeriodSummaryResponse>(
            periods.Select(period => new AccountingPeriodSummaryResponse(
                period.Id,
                period.Name,
                period.StartDate,
                period.EndDate,
                StatusName(period.Status),
                period.TotalShareUnits,
                period.SnapshotMemberCount,
                period.CreatedBy,
                period.CreatedAt,
                period.ClosedBy,
                period.ClosedAt)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);
    }

    public async Task<ManagementResult<AccountingPeriodDetailResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var period = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (period is null)
        {
            return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        var memberShares = await _dbContext.PeriodMemberShares
            .AsNoTracking()
            .Where(share => share.PeriodId == id)
            .OrderBy(share => share.MemberId)
            .Select(share => new PeriodMemberShareSnapshotResponse(
                share.MemberId,
                share.ShareWeight,
                share.CreatedAt))
            .ToArrayAsync(cancellationToken);

        return ManagementResult<AccountingPeriodDetailResponse>.Success(
            ToDetailResponse(period, memberShares));
    }

    public async Task<ManagementResult<AccountingPeriodDetailResponse>> UpdateDraftAsync(
        int id,
        UpdateAccountingPeriodRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidatePeriodFields(
            request.Name,
            request.StartDate,
            request.EndDate,
            out var name,
            out var startDate,
            out var endDate);

        if (validationMessage is not null)
        {
            return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var period = await _dbContext.AccountingPeriods
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (period is null)
            {
                return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "Accounting period was not found.");
            }

            if (period.Status != DraftStatus)
            {
                return Conflict("Only Draft accounting periods can be updated.");
            }

            if (await HasOverlappingPeriodAsync(
                    startDate,
                    endDate,
                    id,
                    cancellationToken))
            {
                return Conflict("The requested date range overlaps an existing accounting period.");
            }

            if (await _dbContext.AccountingPeriods
                    .AsNoTracking()
                    .AnyAsync(other => other.Id != id && other.Name == name, cancellationToken))
            {
                return Conflict("An accounting period with this name already exists.");
            }

            var oldValues = new
            {
                period.Name,
                period.StartDate,
                period.EndDate
            };

            period.Name = name;
            period.StartDate = startDate;
            period.EndDate = endDate;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(AccountingPeriod),
                period.Id,
                "Updated",
                oldValues,
                new
                {
                    period.Name,
                    period.StartDate,
                    period.EndDate
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict("An accounting period with this name already exists.");
        }
    }

    public async Task<ManagementResult<AccountingPeriodDetailResponse>> OpenAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var period = await _dbContext.AccountingPeriods
                .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

            if (period is null)
            {
                return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                    ManagementErrorCode.NotFound,
                    "Accounting period was not found.");
            }

            if (period.Status != DraftStatus)
            {
                return Conflict("Only Draft accounting periods can be opened.");
            }

            if (await HasOverlappingPeriodAsync(
                    period.StartDate,
                    period.EndDate,
                    id,
                    cancellationToken))
            {
                return Conflict("This period overlaps an existing accounting period and cannot be opened.");
            }

            if (await _dbContext.PeriodMemberShares
                    .AsNoTracking()
                    .AnyAsync(share => share.PeriodId == id, cancellationToken))
            {
                return Conflict("This Draft period already has share snapshots; opening was stopped to prevent duplicates.");
            }

            var activeMembers = await _dbContext.Members
                .AsNoTracking()
                .Where(member => member.IsActive)
                .OrderBy(member => member.Id)
                .Select(member => new
                {
                    member.Id,
                    member.ShareWeight
                })
                .ToListAsync(cancellationToken);

            if (activeMembers.Count == 0)
            {
                return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                    ManagementErrorCode.Validation,
                    "The period cannot be opened because there are no active members to snapshot.");
            }

            if (activeMembers.Any(member => member.ShareWeight <= 0))
            {
                return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                    ManagementErrorCode.Validation,
                    "Every active member must have a positive share weight before the period is opened.");
            }

            var totalShareUnits = activeMembers.Sum(member => member.ShareWeight);
            if (totalShareUnits <= 0 || totalShareUnits > MaximumTotalShareUnits)
            {
                return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                    ManagementErrorCode.Validation,
                    "The total share units must be greater than zero and within the supported range.");
            }

            var now = DateTime.UtcNow;
            var snapshots = activeMembers.Select(member => new PeriodMemberShare
            {
                PeriodId = period.Id,
                MemberId = member.Id,
                ShareWeight = member.ShareWeight,
                CreatedAt = now
            }).ToArray();

            _dbContext.PeriodMemberShares.AddRange(snapshots);

            var oldValues = new
            {
                Status = StatusName(period.Status),
                period.TotalShareUnits
            };

            period.Status = OpenStatus;
            period.TotalShareUnits = totalShareUnits;

            ManagementAuditLogWriter.Add(
                _dbContext,
                actorUserId,
                nameof(AccountingPeriod),
                period.Id,
                "Opened",
                oldValues,
                new
                {
                    Status = StatusName(period.Status),
                    period.TotalShareUnits,
                    SnapshotMemberCount = snapshots.Length
                });

            await _dbContext.SaveChangesAsync(cancellationToken);

            foreach (var snapshot in snapshots)
            {
                ManagementAuditLogWriter.Add(
                    _dbContext,
                    actorUserId,
                    nameof(PeriodMemberShare),
                    snapshot.Id,
                    "Created",
                    oldValues: null,
                    newValues: new
                    {
                        snapshot.Id,
                        snapshot.PeriodId,
                        snapshot.MemberId,
                        snapshot.ShareWeight
                    });
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict("One or more member share snapshots already exist for this period.");
        }
    }

    public async Task<ManagementResult<AccountingPeriodDetailResponse>> CloseAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (period is null)
        {
            return ManagementResult<AccountingPeriodDetailResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (period.Status != OpenStatus)
        {
            return Conflict("Only Open accounting periods can be closed.");
        }

        var closedAt = DateTime.UtcNow;
        var oldValues = new
        {
            Status = StatusName(period.Status),
            period.ClosedBy,
            period.ClosedAt
        };

        period.Status = ClosedStatus;
        period.ClosedBy = actorUserId;
        period.ClosedAt = closedAt;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(AccountingPeriod),
            period.Id,
            "Closed",
            oldValues,
            new
            {
                Status = StatusName(period.Status),
                period.ClosedBy,
                period.ClosedAt,
                period.TotalShareUnits
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task<bool> HasOverlappingPeriodAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? excludedPeriodId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.AccountingPeriods
            .AsNoTracking()
            .Where(period => period.StartDate < endDate && startDate < period.EndDate);

        if (excludedPeriodId.HasValue)
        {
            query = query.Where(period => period.Id != excludedPeriodId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    private static string? ValidatePeriodFields(
        string? requestedName,
        DateOnly? requestedStartDate,
        DateOnly? requestedEndDate,
        out string name,
        out DateOnly startDate,
        out DateOnly endDate)
    {
        name = requestedName?.Trim() ?? string.Empty;
        startDate = requestedStartDate.GetValueOrDefault();
        endDate = requestedEndDate.GetValueOrDefault();

        if (string.IsNullOrWhiteSpace(name) || name.Length > 150)
        {
            return "Name is required and must not exceed 150 characters.";
        }

        if (!requestedStartDate.HasValue || !requestedEndDate.HasValue)
        {
            return "StartDate and EndDate are required.";
        }

        if (startDate >= endDate)
        {
            return "StartDate must be earlier than EndDate.";
        }

        return null;
    }

    private static string StatusName(byte status) => status switch
    {
        DraftStatus => "Draft",
        OpenStatus => "Open",
        ClosedStatus => "Closed",
        _ => "Unknown"
    };

    private static AccountingPeriodDetailResponse ToDetailResponse(
        AccountingPeriod period,
        PeriodMemberShareSnapshotResponse[] memberShares)
    {
        return new AccountingPeriodDetailResponse(
            period.Id,
            period.Name,
            period.StartDate,
            period.EndDate,
            StatusName(period.Status),
            period.TotalShareUnits,
            period.CreatedBy,
            period.CreatedAt,
            period.ClosedBy,
            period.ClosedAt,
            memberShares);
    }

    private static ManagementResult<AccountingPeriodDetailResponse> Conflict(string message) =>
        ManagementResult<AccountingPeriodDetailResponse>.Failure(
            ManagementErrorCode.Conflict,
            message);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.GetBaseException() is SqlException sqlException &&
               sqlException.Number is 2601 or 2627;
    }
}
