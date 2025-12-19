# Manual Database Migration Scripts

This folder contains SQL scripts for manually setting up Flaggy database tables without using the auto-migration feature.

## Directory Structure

```
sql/
├── postgresql/      # PostgreSQL migration scripts
├── mysql/          # MySQL migration scripts
└── mssql/          # MS SQL Server migration scripts
```

## When to Use These Scripts

Use these manual migration scripts when:
- You prefer to have full control over database changes
- Your database admin policies require manual schema reviews
- You want to review SQL before execution
- You're working in an environment where auto-migration is disabled

## How to Use

### Option 1: Auto-Migration (Recommended)

The easiest way is to use auto-migration in your application:

```csharp
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "your-connection-string",
        autoMigrate: true  // Enable auto-migration (default)
    );
});
```

### Option 2: Manual Migration

If you prefer manual control, disable auto-migration and run scripts manually:

```csharp
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "your-connection-string",
        autoMigrate: false  // Disable auto-migration
    );
});
```

Then run the appropriate script for your database:

#### PostgreSQL

```bash
psql -U your_user -d your_database -f sql/postgresql/001_initial_setup.sql
```

#### MySQL

```bash
mysql -u your_user -p your_database < sql/mysql/001_initial_setup.sql
```

#### MS SQL Server

Using `sqlcmd`:

```bash
sqlcmd -S your_server -d your_database -i sql/mssql/001_initial_setup.sql
```

Or execute the script using SQL Server Management Studio (SSMS).

## What Gets Created

The migration script creates:

### 1. feature_flags Table

Stores all feature flags with the following columns:
- `key` - Unique identifier for the feature flag (Primary Key)
- `is_enabled` - Boolean indicating if the flag is enabled
- `value` - Optional additional data for the flag
- `description` - Human-readable description
- `created_at` - Timestamp when the flag was created
- `updated_at` - Timestamp when the flag was last updated

### 2. users Table

Stores dashboard users with the following columns:
- `username` - Unique username (Primary Key)
- `password_hash` - BCrypt hashed password
- `email` - Optional email address
- `created_at` - Timestamp when the user was created
- `updated_at` - Timestamp when the user was last updated

### 3. Default Admin User

The script automatically creates a default admin account:
- **Username**: `admin`
- **Password**: `admin`

**⚠️ IMPORTANT**: Change the admin password immediately after first login for security!

## Notes

- Scripts are idempotent and safe to run multiple times
- The password hash in the script is a BCrypt hash of "admin"
- All database providers use snake_case naming convention for consistency:
  - Table names: `feature_flags`, `users`
  - Column names: `key`, `is_enabled`, `value`, `description`, `created_at`, `updated_at`
  - User columns: `username`, `password_hash`, `email`, `created_at`, `updated_at`
- The scripts only create tables and the admin user if they don't already exist
