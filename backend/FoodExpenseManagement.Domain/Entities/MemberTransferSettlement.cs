using System;

namespace FoodExpenseManagement.Domain.Entities;

/// <summary>
/// A recorded member-to-member payment transfer. This is distinct from
/// MemberSettlement, which stores calculated share and balance snapshots.
/// </summary>
public sealed class MemberTransferSettlement
{
    public long Id { get; set; }
    public int PeriodId { get; set; }
    public int PayerMemberId { get; set; }
    public int ReceiverMemberId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly SettlementDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public AccountingPeriod Period { get; set; } = null!;
    public Member PayerMember { get; set; } = null!;
    public Member ReceiverMember { get; set; } = null!;
    public User? CreatedByUser { get; set; }
}
