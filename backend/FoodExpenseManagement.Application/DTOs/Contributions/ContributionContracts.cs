#nullable enable

using System;

namespace FoodExpenseManagement.Application.DTOs.Contributions;

public sealed class CreateContributionRequest
{
    public int? PeriodId { get; init; }
    public int? MemberId { get; init; }
    public DateOnly? ContributionDate { get; init; }
    public decimal? Amount { get; init; }
    public string? Description { get; init; }
}

public sealed class UpdateContributionRequest
{
    public int? PeriodId { get; init; }
    public int? MemberId { get; init; }
    public DateOnly? ContributionDate { get; init; }
    public decimal? Amount { get; init; }
    public string? Description { get; init; }
}

public sealed record ContributionResponse(
    long Id,
    int PeriodId,
    string PeriodName,
    int MemberId,
    string MemberName,
    DateOnly ContributionDate,
    decimal Amount,
    string? Description,
    int? CreatedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
