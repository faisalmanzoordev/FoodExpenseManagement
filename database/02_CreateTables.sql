-- 02_CreateTables.sql
-- Create the complete initial schema for devforhe_expenses.
-- Foreign keys are declared here so the schema is valid before indexes are added.

USE [devforhe_expenses];
GO

SET NOCOUNT ON;
GO

-- =============================================
-- Roles table
-- =============================================
CREATE TABLE dbo.Roles
(
    Id INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_Roles_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(7) NULL,
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Roles_Name UNIQUE NONCLUSTERED (Name)
);
GO

-- =============================================
-- Members table
-- =============================================
CREATE TABLE dbo.Members
(
    Id INT IDENTITY(1,1) NOT NULL,
    FullName NVARCHAR(150) NOT NULL,
    IsActive BIT NOT NULL
        CONSTRAINT DF_Members_IsActive DEFAULT (1),
    JoinedDate DATE NULL,
    LeftDate DATE NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_Members_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(7) NULL,
    CONSTRAINT PK_Members PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Members_ActiveDates CHECK
    (
        LeftDate IS NULL OR LeftDate >= JoinedDate
    )
);
GO

-- =============================================
-- Users table (login accounts)
-- =============================================
CREATE TABLE dbo.Users
(
    Id INT IDENTITY(1,1) NOT NULL,
    MemberId INT NULL,
    UserName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NULL,
    PasswordHash NVARCHAR(500) NOT NULL,
    IsActive BIT NOT NULL
        CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(7) NULL,
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Users_Username UNIQUE NONCLUSTERED (UserName),
    CONSTRAINT FK_Users_Members FOREIGN KEY (MemberId)
        REFERENCES dbo.Members (Id) ON DELETE SET NULL
);
GO

-- =============================================
-- UserRoles junction table
-- The composite primary key is the one and only uniqueness rule for the pair.
-- =============================================
CREATE TABLE dbo.UserRoles
(
    UserId INT NOT NULL,
    RoleId INT NOT NULL,
    AssignedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_UserRoles_AssignedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_UserRoles PRIMARY KEY CLUSTERED (UserId, RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles (Id) ON DELETE CASCADE
);
GO

-- =============================================
-- AccountingPeriods table
-- StartDate is inclusive and EndDate is exclusive.
-- =============================================
CREATE TABLE dbo.AccountingPeriods
(
    Id INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(150) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    Status TINYINT NOT NULL
        CONSTRAINT DF_AccountingPeriods_Status DEFAULT (0), -- 0=Draft, 1=Open, 2=Closed
    CreatedBy INT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_AccountingPeriods_CreatedAt DEFAULT (SYSUTCDATETIME()),
    ClosedBy INT NULL,
    ClosedAt DATETIME2(7) NULL,
    CONSTRAINT PK_AccountingPeriods PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_AccountingPeriods_DateOrder CHECK (StartDate < EndDate),
    CONSTRAINT CK_AccountingPeriods_StatusRange CHECK (Status IN (0, 1, 2)),
    CONSTRAINT UQ_AccountingPeriods_Name UNIQUE NONCLUSTERED (Name),
    CONSTRAINT FK_AccountingPeriods_CreatedBy FOREIGN KEY (CreatedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_AccountingPeriods_ClosedBy FOREIGN KEY (ClosedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- DailyExpenses table
-- Period deletion is intentionally NO ACTION: child financial records must
-- prevent deletion of a referenced accounting period.
-- =============================================
CREATE TABLE dbo.DailyExpenses
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    ExpenseDate DATE NOT NULL,
    Description NVARCHAR(250) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    CreatedBy INT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_DailyExpenses_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(7) NULL,
    CONSTRAINT PK_DailyExpenses PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_DailyExpenses_AmountPositive CHECK (Amount > 0),
    CONSTRAINT FK_DailyExpenses_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DailyExpenses_CreatedBy FOREIGN KEY (CreatedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- Holidays table
-- =============================================
CREATE TABLE dbo.Holidays
(
    Id INT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    HolidayDate DATE NOT NULL,
    Description NVARCHAR(250) NULL,
    CreatedBy INT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_Holidays_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Holidays PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Holidays_PeriodDate UNIQUE NONCLUSTERED (PeriodId, HolidayDate),
    CONSTRAINT FK_Holidays_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Holidays_CreatedBy FOREIGN KEY (CreatedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- MemberContributions table
-- =============================================
CREATE TABLE dbo.MemberContributions
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    MemberId INT NOT NULL,
    ContributionDate DATE NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Remarks NVARCHAR(250) NULL,
    CreatedBy INT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_MemberContributions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(7) NULL,
    CONSTRAINT PK_MemberContributions PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_MemberContributions_AmountPositive CHECK (Amount > 0),
    CONSTRAINT FK_MemberContributions_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_MemberContributions_Member FOREIGN KEY (MemberId)
        REFERENCES dbo.Members (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_MemberContributions_CreatedBy FOREIGN KEY (CreatedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- PeriodMemberShares table (period-specific share-weight snapshot)
-- =============================================
CREATE TABLE dbo.PeriodMemberShares
(
    Id INT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    MemberId INT NOT NULL,
    ShareWeight DECIMAL(8,3) NOT NULL
        CONSTRAINT DF_PeriodMemberShares_ShareWeight DEFAULT (1.000),
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_PeriodMemberShares_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_PeriodMemberShares PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PeriodMemberShares_PeriodMember UNIQUE NONCLUSTERED (PeriodId, MemberId),
    CONSTRAINT CK_PeriodMemberShares_ShareWeightPositive CHECK (ShareWeight > 0),
    CONSTRAINT FK_PeriodMemberShares_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_PeriodMemberShares_Member FOREIGN KEY (MemberId)
        REFERENCES dbo.Members (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- PeriodAdjustments table (credit/debit accounting adjustments)
-- =============================================
CREATE TABLE dbo.PeriodAdjustments
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    AdjustmentType TINYINT NOT NULL, -- 0=Credit, 1=Debit
    Amount DECIMAL(18,2) NOT NULL,
    Description NVARCHAR(300) NOT NULL,
    CreatedBy INT NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_PeriodAdjustments_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_PeriodAdjustments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PeriodAdjustments_Type CHECK (AdjustmentType IN (0, 1)),
    CONSTRAINT CK_PeriodAdjustments_AmountPositive CHECK (Amount > 0),
    CONSTRAINT FK_PeriodAdjustments_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_PeriodAdjustments_CreatedBy FOREIGN KEY (CreatedBy)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- MemberSettlements table (calculated period/member snapshot)
-- =============================================
CREATE TABLE dbo.MemberSettlements
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    PeriodId INT NOT NULL,
    MemberId INT NOT NULL,
    ShareWeight DECIMAL(8,3) NOT NULL,
    ShareAmount DECIMAL(18,2) NOT NULL,
    ContributionTotal DECIMAL(18,2) NOT NULL,
    Balance DECIMAL(18,2) NOT NULL,
    CalculatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_MemberSettlements_CalculatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_MemberSettlements PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_MemberSettlements_PeriodMember UNIQUE NONCLUSTERED (PeriodId, MemberId),
    CONSTRAINT FK_MemberSettlements_Period FOREIGN KEY (PeriodId)
        REFERENCES dbo.AccountingPeriods (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_MemberSettlements_Member FOREIGN KEY (MemberId)
        REFERENCES dbo.Members (Id) ON DELETE NO ACTION
);
GO

-- =============================================
-- AuditLogs table
-- =============================================
CREATE TABLE dbo.AuditLogs
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    UserId INT NULL,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(100) NOT NULL,
    [Action] NVARCHAR(50) NOT NULL,
    OldValues NVARCHAR(MAX) NULL,
    NewValues NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
GO

PRINT N'Tables created successfully.';
GO
