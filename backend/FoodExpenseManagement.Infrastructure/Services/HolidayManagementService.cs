#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.Holidays;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class HolidayManagementService : IHolidayManagementService
{
    private const byte ClosedPeriodStatus = 2;

    private readonly ApplicationDbContext _dbContext;

    public HolidayManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<HolidayResponse>> CreateAsync(
        CreateHolidayRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.HolidayDate,
            request.Title,
            request.Description,
            out var periodId,
            out var holidayDate,
            out var title,
            out var description);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(entity => entity.Id == periodId, cancellationToken);

        if (period is null)
        {
            return NotFound("Accounting period was not found.");
        }

        if (period.Status == ClosedPeriodStatus)
        {
            return Conflict("Holidays in a Closed accounting period cannot be changed.");
        }

        if (!IsDateWithinPeriod(holidayDate, period))
        {
            return Validation("HolidayDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
        }

        if (await _dbContext.Holidays.AsNoTracking().AnyAsync(
                holiday => holiday.PeriodId == periodId && holiday.HolidayDate == holidayDate,
                cancellationToken))
        {
            return Conflict("A holiday already exists for this date and period.");
        }

        var holiday = new Holiday
        {
            PeriodId = periodId,
            HolidayDate = holidayDate,
            Title = title,
            Description = description,
            CreatedBy = actorUserId
        };

        _dbContext.Holidays.Add(holiday);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict("A holiday already exists for this date and period.");
        }

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(Holiday),
            holiday.Id,
            "Created",
            oldValues: null,
            newValues: new
            {
                holiday.Id,
                holiday.PeriodId,
                holiday.HolidayDate,
                holiday.Title,
                holiday.Description
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<HolidayResponse>.Success(ToResponse(holiday, period.Name));
    }

    public async Task<ManagementResult<PagedResult<HolidayResponse>>> GetPageAsync(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFilters(periodId, fromDate, toDate);
        if (validationMessage is not null)
        {
            return ManagementResult<PagedResult<HolidayResponse>>.Failure(
                ManagementErrorCode.Validation,
                validationMessage);
        }

        if (periodId.HasValue && !await _dbContext.AccountingPeriods.AsNoTracking()
                .AnyAsync(period => period.Id == periodId.Value, cancellationToken))
        {
            return ManagementResult<PagedResult<HolidayResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        var query = _dbContext.Holidays.AsNoTracking().AsQueryable();

        if (periodId.HasValue)
        {
            query = query.Where(holiday => holiday.PeriodId == periodId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(holiday => holiday.HolidayDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(holiday => holiday.HolidayDate <= toDate.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(holiday => holiday.HolidayDate)
            .ThenBy(holiday => holiday.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(holiday => new
            {
                holiday.Id,
                holiday.PeriodId,
                PeriodName = holiday.Period.Name,
                holiday.HolidayDate,
                holiday.Title,
                holiday.Description,
                holiday.CreatedBy,
                holiday.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var result = new PagedResult<HolidayResponse>(
            rows.Select(row => new HolidayResponse(
                row.Id,
                row.PeriodId,
                row.PeriodName,
                row.HolidayDate,
                row.Title,
                row.Description,
                row.CreatedBy,
                row.CreatedAt)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);

        return ManagementResult<PagedResult<HolidayResponse>>.Success(result);
    }

    public async Task<ManagementResult<HolidayResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var holiday = await _dbContext.Holidays
            .AsNoTracking()
            .Include(entity => entity.Period)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        return holiday is null
            ? NotFound("Holiday was not found.")
            : ManagementResult<HolidayResponse>.Success(
                ToResponse(holiday, holiday.Period.Name));
    }

    public async Task<ManagementResult<HolidayResponse>> UpdateAsync(
        int id,
        UpdateHolidayRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateFields(
            request.PeriodId,
            request.HolidayDate,
            request.Title,
            request.Description,
            out var targetPeriodId,
            out var holidayDate,
            out var title,
            out var description);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var holiday = await _dbContext.Holidays
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (holiday is null)
        {
            return NotFound("Holiday was not found.");
        }

        var periodIds = new[] { holiday.PeriodId, targetPeriodId }.Distinct().ToArray();
        var periods = await _dbContext.AccountingPeriods
            .Where(period => periodIds.Contains(period.Id))
            .ToListAsync(cancellationToken);

        var sourcePeriod = periods.SingleOrDefault(period => period.Id == holiday.PeriodId);
        var targetPeriod = periods.SingleOrDefault(period => period.Id == targetPeriodId);

        if (sourcePeriod is null || targetPeriod is null)
        {
            return NotFound("The source or target accounting period was not found.");
        }

        if (sourcePeriod.Status == ClosedPeriodStatus || targetPeriod.Status == ClosedPeriodStatus)
        {
            return Conflict("Holidays in a Closed accounting period cannot be changed.");
        }

        if (!IsDateWithinPeriod(holidayDate, targetPeriod))
        {
            return Validation("HolidayDate must be on or after StartDate and earlier than the target period's exclusive EndDate.");
        }

        if (await _dbContext.Holidays.AsNoTracking().AnyAsync(
                other => other.Id != id &&
                         other.PeriodId == targetPeriodId &&
                         other.HolidayDate == holidayDate,
                cancellationToken))
        {
            return Conflict("A holiday already exists for this date and period.");
        }

        var oldValues = new
        {
            holiday.PeriodId,
            holiday.HolidayDate,
            holiday.Title,
            holiday.Description
        };

        holiday.PeriodId = targetPeriodId;
        holiday.HolidayDate = holidayDate;
        holiday.Title = title;
        holiday.Description = description;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(Holiday),
            holiday.Id,
            "Updated",
            oldValues,
            new
            {
                holiday.PeriodId,
                holiday.HolidayDate,
                holiday.Title,
                holiday.Description
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict("A holiday already exists for this date and period.");
        }

        return ManagementResult<HolidayResponse>.Success(
            ToResponse(holiday, targetPeriod.Name));
    }

    public async Task<ManagementResult<HolidayDeletedResponse>> DeleteAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var holiday = await _dbContext.Holidays
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (holiday is null)
        {
            return ManagementResult<HolidayDeletedResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Holiday was not found.");
        }

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(entity => entity.Id == holiday.PeriodId, cancellationToken);

        if (period is null)
        {
            return ManagementResult<HolidayDeletedResponse>.Failure(
                ManagementErrorCode.NotFound,
                "The holiday's accounting period was not found.");
        }

        if (period.Status == ClosedPeriodStatus)
        {
            return ManagementResult<HolidayDeletedResponse>.Failure(
                ManagementErrorCode.Conflict,
                "Holidays in a Closed accounting period cannot be changed.");
        }

        var oldValues = new
        {
            holiday.Id,
            holiday.PeriodId,
            holiday.HolidayDate,
            holiday.Title,
            holiday.Description
        };

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(Holiday),
            holiday.Id,
            "Deleted",
            oldValues,
            newValues: null);

        _dbContext.Holidays.Remove(holiday);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<HolidayDeletedResponse>.Success(
            new HolidayDeletedResponse(id));
    }

    private static string? ValidateFields(
        int? requestedPeriodId,
        DateOnly? requestedDate,
        string? requestedTitle,
        string? requestedDescription,
        out int periodId,
        out DateOnly holidayDate,
        out string title,
        out string? description)
    {
        periodId = requestedPeriodId.GetValueOrDefault();
        holidayDate = requestedDate.GetValueOrDefault();
        title = requestedTitle?.Trim() ?? string.Empty;
        description = NormalizeOptionalDescription(requestedDescription);

        if (!requestedPeriodId.HasValue || periodId <= 0)
        {
            return "PeriodId is required and must be positive.";
        }

        if (!requestedDate.HasValue)
        {
            return "HolidayDate is required.";
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > 250)
        {
            return "Title is required and must not exceed 250 characters.";
        }

        if (requestedDescription is not null && requestedDescription.Trim().Length > 250)
        {
            return "Description must not exceed 250 characters.";
        }

        return null;
    }

    private static string? ValidateFilters(
        int? periodId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        if (periodId.HasValue && periodId.Value <= 0)
        {
            return "periodId must be positive when supplied.";
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return "fromDate must be earlier than or equal to toDate.";
        }

        return null;
    }

    private static string? NormalizeOptionalDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var trimmed = description.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private static bool IsDateWithinPeriod(DateOnly date, AccountingPeriod period)
    {
        return date >= period.StartDate && date < period.EndDate;
    }

    private static HolidayResponse ToResponse(Holiday holiday, string periodName)
    {
        return new HolidayResponse(
            holiday.Id,
            holiday.PeriodId,
            periodName,
            holiday.HolidayDate,
            holiday.Title,
            holiday.Description,
            holiday.CreatedBy,
            holiday.CreatedAt);
    }

    private static ManagementResult<HolidayResponse> Validation(string message) =>
        ManagementResult<HolidayResponse>.Failure(ManagementErrorCode.Validation, message);

    private static ManagementResult<HolidayResponse> Conflict(string message) =>
        ManagementResult<HolidayResponse>.Failure(ManagementErrorCode.Conflict, message);

    private static ManagementResult<HolidayResponse> NotFound(string message) =>
        ManagementResult<HolidayResponse>.Failure(ManagementErrorCode.NotFound, message);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.GetBaseException() is SqlException sqlException &&
               sqlException.Number is 2601 or 2627;
    }
}
