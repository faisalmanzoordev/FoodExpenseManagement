#nullable enable

using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FoodExpenseManagement.Application.DTOs.DailyExpenses;
using FoodExpenseManagement.Application.DTOs.Management;
using FoodExpenseManagement.Application.Interfaces;
using FoodExpenseManagement.Domain.Entities;
using FoodExpenseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodExpenseManagement.Infrastructure.Services;

public sealed class DailyExpenseManagementService : IDailyExpenseManagementService
{
    private const byte OpenPeriodStatus = 1;
    private const decimal MaximumExpenseAmount = 9999999999999999.99m;

    private readonly ApplicationDbContext _dbContext;

    public DailyExpenseManagementService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ManagementResult<DailyExpenseResponse>> CreateAsync(
        CreateDailyExpenseRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!request.PeriodId.HasValue || request.PeriodId.Value <= 0)
        {
            return Validation("PeriodId is required and must be positive.");
        }

        var validationMessage = ValidateExpenseFields(
            request.ExpenseDate,
            request.Description,
            request.Amount,
            out var expenseDate,
            out var description,
            out var amount);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(
                entity => entity.Id == request.PeriodId.Value,
                cancellationToken);

        if (period is null)
        {
            return ManagementResult<DailyExpenseResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        if (period.Status != OpenPeriodStatus)
        {
            return Conflict("Expenses can only be created while the accounting period is Open.");
        }

        if (!IsDateWithinPeriod(expenseDate, period))
        {
            return Validation(
                "ExpenseDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
        }

        var expense = new DailyExpense
        {
            PeriodId = period.Id,
            ExpenseDate = expenseDate,
            Description = description,
            Amount = amount,
            CreatedBy = actorUserId
        };

        _dbContext.DailyExpenses.Add(expense);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(DailyExpense),
            expense.Id,
            "Created",
            oldValues: null,
            newValues: new
            {
                expense.Id,
                expense.PeriodId,
                expense.ExpenseDate,
                expense.Description,
                expense.Amount
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<DailyExpenseResponse>.Success(
            ToResponse(expense, period.Name));
    }

    public async Task<ManagementResult<PagedResult<DailyExpenseResponse>>> GetPageAsync(
        int periodId,
        int pageNumber,
        int pageSize,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return ManagementResult<PagedResult<DailyExpenseResponse>>.Failure(
                ManagementErrorCode.Validation,
                "fromDate must be earlier than or equal to toDate.");
        }

        var periodExists = await _dbContext.AccountingPeriods
            .AsNoTracking()
            .AnyAsync(period => period.Id == periodId, cancellationToken);

        if (!periodExists)
        {
            return ManagementResult<PagedResult<DailyExpenseResponse>>.Failure(
                ManagementErrorCode.NotFound,
                "Accounting period was not found.");
        }

        var query = _dbContext.DailyExpenses
            .AsNoTracking()
            .Where(expense => expense.PeriodId == periodId);

        if (fromDate.HasValue)
        {
            query = query.Where(expense => expense.ExpenseDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(expense => expense.ExpenseDate <= toDate.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(expense => expense.ExpenseDate)
            .ThenByDescending(expense => expense.Id)
            .Skip(checked((pageNumber - 1) * pageSize))
            .Take(pageSize)
            .Select(expense => new
            {
                expense.Id,
                expense.PeriodId,
                PeriodName = expense.Period.Name,
                expense.ExpenseDate,
                expense.Description,
                expense.Amount,
                expense.CreatedBy,
                expense.CreatedAt,
                expense.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var result = new PagedResult<DailyExpenseResponse>(
            rows.Select(row => new DailyExpenseResponse(
                row.Id,
                row.PeriodId,
                row.PeriodName,
                row.ExpenseDate,
                row.Description,
                row.Amount,
                row.CreatedBy,
                row.CreatedAt,
                row.UpdatedAt)).ToArray(),
            pageNumber,
            pageSize,
            totalCount);

        return ManagementResult<PagedResult<DailyExpenseResponse>>.Success(result);
    }

    public async Task<ManagementResult<DailyExpenseResponse>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var expense = await _dbContext.DailyExpenses
            .AsNoTracking()
            .Include(entity => entity.Period)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        return expense is null
            ? ManagementResult<DailyExpenseResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Daily expense was not found.")
            : ManagementResult<DailyExpenseResponse>.Success(
                ToResponse(expense, expense.Period.Name));
    }

    public async Task<ManagementResult<DailyExpenseResponse>> UpdateAsync(
        long id,
        UpdateDailyExpenseRequest request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateExpenseFields(
            request.ExpenseDate,
            request.Description,
            request.Amount,
            out var expenseDate,
            out var description,
            out var amount);

        if (validationMessage is not null)
        {
            return Validation(validationMessage);
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var expense = await _dbContext.DailyExpenses
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        if (expense is null)
        {
            return ManagementResult<DailyExpenseResponse>.Failure(
                ManagementErrorCode.NotFound,
                "Daily expense was not found.");
        }

        var period = await _dbContext.AccountingPeriods
            .SingleOrDefaultAsync(
                entity => entity.Id == expense.PeriodId,
                cancellationToken);

        if (period is null)
        {
            return ManagementResult<DailyExpenseResponse>.Failure(
                ManagementErrorCode.NotFound,
                "The accounting period for this expense was not found.");
        }

        if (period.Status != OpenPeriodStatus)
        {
            return Conflict("Expenses can only be modified while the accounting period is Open.");
        }

        if (!IsDateWithinPeriod(expenseDate, period))
        {
            return Validation(
                "ExpenseDate must be on or after StartDate and earlier than the period's exclusive EndDate.");
        }

        var oldValues = new
        {
            expense.PeriodId,
            expense.ExpenseDate,
            expense.Description,
            expense.Amount
        };

        expense.ExpenseDate = expenseDate;
        expense.Description = description;
        expense.Amount = amount;
        expense.UpdatedAt = DateTime.UtcNow;

        ManagementAuditLogWriter.Add(
            _dbContext,
            actorUserId,
            nameof(DailyExpense),
            expense.Id,
            "Updated",
            oldValues,
            new
            {
                expense.PeriodId,
                expense.ExpenseDate,
                expense.Description,
                expense.Amount
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ManagementResult<DailyExpenseResponse>.Success(
            ToResponse(expense, period.Name));
    }

    private static string? ValidateExpenseFields(
        DateOnly? requestedDate,
        string? requestedDescription,
        decimal? requestedAmount,
        out DateOnly expenseDate,
        out string description,
        out decimal amount)
    {
        expenseDate = requestedDate.GetValueOrDefault();
        description = requestedDescription?.Trim() ?? string.Empty;
        amount = requestedAmount.GetValueOrDefault();

        if (!requestedDate.HasValue)
        {
            return "ExpenseDate is required.";
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length > 250)
        {
            return "Description is required and must not exceed 250 characters.";
        }

        if (!requestedAmount.HasValue ||
            amount <= 0 ||
            amount > MaximumExpenseAmount ||
            decimal.Round(amount, 2, MidpointRounding.ToEven) != amount)
        {
            return "Amount must be greater than zero, have at most two decimal places, and fit decimal(18,2).";
        }

        return null;
    }

    private static bool IsDateWithinPeriod(DateOnly expenseDate, AccountingPeriod period)
    {
        return expenseDate >= period.StartDate && expenseDate < period.EndDate;
    }

    private static DailyExpenseResponse ToResponse(DailyExpense expense, string periodName)
    {
        return new DailyExpenseResponse(
            expense.Id,
            expense.PeriodId,
            periodName,
            expense.ExpenseDate,
            expense.Description,
            expense.Amount,
            expense.CreatedBy,
            expense.CreatedAt,
            expense.UpdatedAt);
    }

    private static ManagementResult<DailyExpenseResponse> Validation(string message) =>
        ManagementResult<DailyExpenseResponse>.Failure(
            ManagementErrorCode.Validation,
            message);

    private static ManagementResult<DailyExpenseResponse> Conflict(string message) =>
        ManagementResult<DailyExpenseResponse>.Failure(
            ManagementErrorCode.Conflict,
            message);
}
