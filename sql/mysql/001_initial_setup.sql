-- Migration 001: Initial database setup
-- Creates feature_flags and users tables for Flaggy
-- Run this script to manually set up the database without using auto-migration

-- Create feature_flags table
CREATE TABLE IF NOT EXISTS feature_flags (
    `key` VARCHAR(255) PRIMARY KEY,
    is_enabled BOOLEAN NOT NULL DEFAULT FALSE,
    `value` TEXT NULL,
    description TEXT NULL,
    created_at DATETIME NULL,
    updated_at DATETIME NULL
);

-- Create users table for dashboard authentication
CREATE TABLE IF NOT EXISTS users (
    username VARCHAR(255) PRIMARY KEY,
    password_hash VARCHAR(500) NOT NULL,
    email VARCHAR(255) NULL,
    created_at DATETIME NULL,
    updated_at DATETIME NULL
);

-- Insert default admin user only if users table is empty
-- The password hash below is for 'admin' password
-- IMPORTANT: Change this password after first login for security!
INSERT INTO users (username, password_hash, email, created_at, updated_at)
SELECT 'admin', '$2a$11$N9qo8uLOickgx2ZMRZoMye7dARzu/ijZy7f5pLB8C9CKZ3POCJo5u', NULL, NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM users LIMIT 1);
