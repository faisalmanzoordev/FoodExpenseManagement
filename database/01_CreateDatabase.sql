-- 01_CreateDatabase.sql
-- Create the application database only when it does not already exist.
-- This script never drops or replaces an existing database.

USE [master];
GO

SET NOCOUNT ON;
GO

IF DB_ID(N'devforhe_expenses') IS NULL
BEGIN
    CREATE DATABASE [devforhe_expenses];
    PRINT N'Database devforhe_expenses created.';
END
ELSE
BEGIN
    PRINT N'Database devforhe_expenses already exists. No action taken.';
END;
GO

USE [devforhe_expenses];
GO
