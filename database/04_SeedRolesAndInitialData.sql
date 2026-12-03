-- 04_SeedRolesAndInitialData.sql
-- Seed the required roles without duplicating rows when this script is rerun.

USE [devforhe_expenses];
GO

SET NOCOUNT ON;
GO

-- The unique constraint on Roles.Name is the final safeguard against duplicates.
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Admin')
BEGIN
    INSERT INTO dbo.Roles (Name)
    VALUES (N'Admin');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Treasurer')
BEGIN
    INSERT INTO dbo.Roles (Name)
    VALUES (N'Treasurer');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Member')
BEGIN
    INSERT INTO dbo.Roles (Name)
    VALUES (N'Member');
END;

PRINT N'Role seeding completed. Existing role rows were left unchanged.';

-- No hardcoded admin user or password is inserted here.
-- The initial Admin user must be provisioned through the application's secure
-- onboarding flow. Store only a trusted, securely generated password hash in
-- dbo.Users.PasswordHash; never store a plaintext password.
GO
