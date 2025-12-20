-- Migration 001: Initial database setup
-- Creates feature_flags and users tables for Flaggy
-- Run this script to manually set up the database without using auto-migration

-- Create feature_flags table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[feature_flags]') AND type in (N'U'))
BEGIN
    CREATE TABLE [feature_flags] (
        [key] NVARCHAR(255) PRIMARY KEY,
        is_enabled BIT NOT NULL DEFAULT 0,
        [value] NVARCHAR(MAX) NULL,
        description NVARCHAR(MAX) NULL,
        created_at DATETIME2 NULL,
        updated_at DATETIME2 NULL
    )
END

-- Create users table for dashboard authentication
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[users]') AND type in (N'U'))
BEGIN
    CREATE TABLE [users] (
        username NVARCHAR(255) PRIMARY KEY,
        password_hash NVARCHAR(500) NOT NULL,
        email NVARCHAR(255) NULL,
        created_at DATETIME2 NULL,
        updated_at DATETIME2 NULL
    )
END;

-- Insert default admin user only if users table is empty
-- The password hash below is for 'admin' password
-- IMPORTANT: Change this password after first login for security!
IF NOT EXISTS (SELECT 1 FROM [users])
BEGIN
    INSERT INTO [users] (username, password_hash, email, created_at, updated_at)
    VALUES ('admin', '$2a$11$N9qo8uLOickgx2ZMRZoMye7dARzu/ijZy7f5pLB8C9CKZ3POCJo5u', NULL, GETUTCDATE(), GETUTCDATE())
END
