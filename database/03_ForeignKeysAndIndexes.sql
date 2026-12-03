-- 03_ForeignKeysAndIndexes.sql
-- Foreign-key constraints are defined in 02_CreateTables.sql.
-- Add only indexes that support the expected accounting, member-history,
-- role-lookup, and audit-history access paths. Unique constraints declared
-- on tables already provide their own supporting unique indexes.

USE [devforhe_expenses];
GO

SET NOCOUNT ON;
GO

-- Optional email addresses are unique when supplied; NULL values are excluded,
-- allowing multiple users to have no email address.
CREATE UNIQUE NONCLUSTERED INDEX UX_Users_Email_NotNull
    ON dbo.Users (Email)
    WHERE Email IS NOT NULL;
GO

-- Period lists are commonly filtered by status and ordered chronologically.
CREATE NONCLUSTERED INDEX IX_AccountingPeriods_Status_StartDate
    ON dbo.AccountingPeriods (Status ASC, StartDate DESC)
    INCLUDE (EndDate, Name, ClosedAt);
GO

-- Efficient active-member listing without a low-selectivity all-row IsActive index.
CREATE NONCLUSTERED INDEX IX_Members_Active_FullName
    ON dbo.Members (FullName ASC)
    INCLUDE (JoinedDate, LeftDate)
    WHERE IsActive = 1;
GO

-- Supports member-to-login lookup and the Users.MemberId foreign key.
CREATE NONCLUSTERED INDEX IX_Users_MemberId
    ON dbo.Users (MemberId);
GO

-- The primary key already supports lookups by UserId. This reverse-order index
-- supports role membership queries and the Roles foreign key.
CREATE NONCLUSTERED INDEX IX_UserRoles_RoleId_UserId
    ON dbo.UserRoles (RoleId, UserId);
GO

-- Period/date filtering and amount aggregation for expense reports.
-- The leading PeriodId also supports the PeriodId foreign key.
CREATE NONCLUSTERED INDEX IX_DailyExpenses_Period_ExpenseDate
    ON dbo.DailyExpenses (PeriodId ASC, ExpenseDate ASC)
    INCLUDE (Amount);
GO

-- The unique PeriodId/HolidayDate constraint already supports period lookups,
-- duplicate prevention, and the Holidays.PeriodId foreign key.

-- Settlement calculations aggregate contributions per member within a period.
CREATE NONCLUSTERED INDEX IX_MemberContributions_Period_Member_Date
    ON dbo.MemberContributions (PeriodId ASC, MemberId ASC, ContributionDate ASC)
    INCLUDE (Amount);
GO

-- Member-scoped contribution history and the MemberContributions.MemberId FK.
CREATE NONCLUSTERED INDEX IX_MemberContributions_Member_Date
    ON dbo.MemberContributions (MemberId ASC, ContributionDate DESC)
    INCLUDE (PeriodId, Amount);
GO

-- The unique PeriodId/MemberId constraint supports period-based share snapshots.
-- This reverse-order index supports a member's history and the MemberId foreign key.
CREATE NONCLUSTERED INDEX IX_PeriodMemberShares_Member_Period
    ON dbo.PeriodMemberShares (MemberId ASC, PeriodId ASC)
    INCLUDE (ShareWeight);
GO

-- Period-level credit/debit aggregation for net shared expense calculations.
CREATE NONCLUSTERED INDEX IX_PeriodAdjustments_Period_Type
    ON dbo.PeriodAdjustments (PeriodId ASC, AdjustmentType ASC)
    INCLUDE (Amount);
GO

-- The unique PeriodId/MemberId constraint supports period settlement retrieval.
-- This index supports member-scoped historical reports and the MemberId foreign key.
CREATE NONCLUSTERED INDEX IX_MemberSettlements_Member_Period
    ON dbo.MemberSettlements (MemberId ASC, PeriodId ASC)
    INCLUDE (ShareWeight, ShareAmount, ContributionTotal, Balance, CalculatedAt);
GO

-- Per-entity audit timeline and general newest-first audit-log paging.
CREATE NONCLUSTERED INDEX IX_AuditLogs_Entity_EntityId_CreatedAt
    ON dbo.AuditLogs (EntityName ASC, EntityId ASC, CreatedAt DESC)
    INCLUDE ([Action], UserId);
GO

CREATE NONCLUSTERED INDEX IX_AuditLogs_CreatedAt
    ON dbo.AuditLogs (CreatedAt DESC);
GO

PRINT N'Indexes created successfully.';
GO
