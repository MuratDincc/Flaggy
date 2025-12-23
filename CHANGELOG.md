# Changelog

All notable changes to Flaggy will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Unified `AddFlaggy` configuration API with fluent methods
- `DatabaseProvider` enum for database provider selection
- Fluent API methods:
  - `UseInMemory()` - Configure in-memory storage
  - `UsePostgreSQL()` - Configure PostgreSQL provider
  - `UseMySQL()` - Configure MySQL provider
  - `UseMsSql()` - Configure MS SQL Server provider
  - `UseMongoDb()` - Configure MongoDB provider
  - `UseMemoryCache()` - Configure memory caching
  - `UseRedisCache()` - Configure Redis caching
- Dynamic provider loading using Reflection
- Cache clear functionality with confirmation dialog
- Admin user protection (system admin cannot be deleted)
- Cache Clear button in UI dashboard

### Changed
- **BREAKING**: Consolidated all provider-specific extension methods into single `AddFlaggy` method
- **BREAKING**: Login authentication now uses only database passwords (removed fallback to config-based auth)
- Improved UI with "Clear Cache" button next to Logout
- Admin user now displays "(System Admin)" badge in users list
- Delete button hidden for admin user in UI

### Fixed
- User provider migration issue (added missing migration 001 and 002 to user providers)
- Feature Flags page Users tab navigation (corrected URL construction from `${basePath}` to proper interpolation)
- PostgreSQL, MySQL, and MsSql user provider migration initialization

### Deprecated
- `AddFlaggyPostgreSql()` extension method (use `AddFlaggy` with `UsePostgreSQL()` instead)
- `AddFlaggyMySql()` extension method (use `AddFlaggy` with `UseMySQL()` instead)
- `AddFlaggyMsSql()` extension method (use `AddFlaggy` with `UseMsSql()` instead)

### Migration Guide

**Old API:**
```csharp
using Flaggy.Provider.PostgreSQL.Extensions;

builder.Services.AddFlaggyPostgreSql(
    connectionString: "Host=localhost;...",
    cacheExpiration: TimeSpan.FromMinutes(5),
    autoMigrate: true
);
```

**New Unified API:**
```csharp
using Flaggy.Extensions;

builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "Host=localhost;...",
        autoMigrate: true);

    options.UseMemoryCache(cacheExpiration: TimeSpan.FromMinutes(5));
});
```

## [0.1.0] - Initial Release

### Added
- Core feature flag functionality
- In-memory provider
- PostgreSQL provider with auto-migration
- MySQL provider with auto-migration
- MS SQL Server provider with auto-migration
- MongoDB provider with auto-migration
- Memory caching support
- Redis caching support
- Web UI Dashboard
- User management with BCrypt password hashing
- Programmatic flag management API
- Flag values support (string, int, double)
- Automatic database migration system
- Default admin user creation
- Cookie-based authentication
- Flag CRUD operations via dashboard
- User CRUD operations via dashboard

[Unreleased]: https://github.com/MuratDincc/Flaggy/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/MuratDincc/Flaggy/releases/tag/v0.1.0
