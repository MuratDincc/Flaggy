-- Migration 001: Initial database setup
-- Creates feature_flags and users tables for Flaggy
-- Run this script to manually set up the database without using auto-migration

-- Create feature_flags table
CREATE TABLE IF NOT EXISTS feature_flags (
    `Key` VARCHAR(255) PRIMARY KEY,
    IsEnabled BOOLEAN NOT NULL DEFAULT FALSE,
    `Value` TEXT NULL,
    Description TEXT NULL,
    CreatedAt DATETIME NULL,
    UpdatedAt DATETIME NULL
);

-- Create users table for dashboard authentication
CREATE TABLE IF NOT EXISTS users (
    Username VARCHAR(255) PRIMARY KEY,
    PasswordHash VARCHAR(500) NOT NULL,
    Email VARCHAR(255) NULL,
    CreatedAt DATETIME NULL,
    UpdatedAt DATETIME NULL
);

-- Insert default admin user only if users table is empty
-- The password hash below is for 'admin' password
-- IMPORTANT: Change this password after first login for security!
INSERT INTO users (Username, PasswordHash, Email, CreatedAt, UpdatedAt)
SELECT 'admin', '$2a$11$N9qo8uLOickgx2ZMRZoMye7dARzu/ijZy7f5pLB8C9CKZ3POCJo5u', NULL, NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM users LIMIT 1);
