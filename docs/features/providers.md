# Providers

Flaggy supports multiple storage providers, allowing you to choose the best backend for your application. Each provider implements the `IFeatureFlagProvider` interface and comes with automatic migration support for seamless database schema management.

## Overview

| Provider | Best For | Package | Auto-Migration |
|----------|----------|---------|----------------|
| InMemory | Development, Testing, Small Apps | `Flaggy` (Core) | N/A (JSON file) |
| MySQL | Production MySQL databases | `Flaggy.Provider.MySQL` | Yes |
| PostgreSQL | Production PostgreSQL databases | `Flaggy.Provider.PostgreSQL` | Yes |
| MS SQL Server | Production SQL Server databases | `Flaggy.Provider.MsSql` | Yes |
| MongoDB | Production NoSQL databases | `Flaggy.Provider.MongoDB` | Yes |

## InMemory Provider

The InMemory provider stores feature flags in memory with JSON file persistence for durability across application restarts. Perfect for development, testing, and small applications.

### Features

- No database required
- JSON file persistence
- Fast read/write operations
- Ideal for local development
- Perfect for unit/integration testing

### Installation

The InMemory provider is included in the core Flaggy package:

```bash
dotnet add package Flaggy
```

### Configuration

#### Default Configuration

By default, flags are persisted to `flaggy-flags.json` in the current directory:

```csharp
using Flaggy.Extensions;
using Flaggy.Providers;

var builder = WebApplication.CreateBuilder(args);

// Use default file path (./flaggy-flags.json)
builder.Services.AddFlaggy(new InMemoryFeatureFlagProvider());

var app = builder.Build();
app.Run();
```

#### Custom File Path

Specify a custom path for the JSON file:

```csharp
using Flaggy.Extensions;
using Flaggy.Providers;

// Custom file path
builder.Services.AddFlaggy(
    new InMemoryFeatureFlagProvider("./data/my-flags.json")
);

// Relative path
builder.Services.AddFlaggy(
    new InMemoryFeatureFlagProvider("./config/flags.json")
);

// Absolute path
builder.Services.AddFlaggy(
    new InMemoryFeatureFlagProvider("/var/app/flags/features.json")
);
```

### JSON File Format

The JSON file stores flags in a simple array format:

```json
[
  {
    "Key": "new-feature",
    "IsEnabled": true,
    "Value": "v2",
    "Description": "New feature flag",
    "CreatedAt": "2025-01-15T10:30:00Z",
    "UpdatedAt": "2025-01-15T12:45:00Z"
  },
  {
    "Key": "beta-mode",
    "IsEnabled": false,
    "Value": null,
    "Description": "Beta features",
    "CreatedAt": "2025-01-10T08:00:00Z",
    "UpdatedAt": "2025-01-10T08:00:00Z"
  }
]
```

### Best Practices

1. **Development**: Use InMemory provider for rapid development without database setup
2. **Testing**: Perfect for unit tests and integration tests
3. **File Location**: Store the JSON file in a persistent location for production-like scenarios
4. **Version Control**: Consider adding the JSON file to `.gitignore` to avoid conflicts
5. **Migration Path**: Start with InMemory, then migrate to a database provider when needed

## MySQL Provider

The MySQL provider offers production-ready storage with automatic schema migration and version tracking.

### Features

- Production-ready MySQL support
- Automatic database migration
- Version tracking with `flaggy_migrations` table
- User management with BCrypt password hashing
- Optimized queries with proper indexing

### Installation

```bash
dotnet add package Flaggy
dotnet add package Flaggy.Provider.MySQL
```

### Configuration

```csharp
using Flaggy.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Basic configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: "Server=localhost;Database=myapp;User=root;Password=pass;"
    );
});

// Full configuration with all options
builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: "Server=localhost;Database=myapp;User=root;Password=pass;",
        tableName: "feature_flags",        // optional
        userTableName: "users",            // optional
        autoMigrate: true                  // optional
    );
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});

var app = builder.Build();
app.Run();
```

### Connection String Examples

```csharp
// Basic connection
"Server=localhost;Database=myapp;User=root;Password=pass;"

// With port
"Server=localhost;Port=3306;Database=myapp;User=root;Password=pass;"

// SSL connection
"Server=localhost;Database=myapp;User=root;Password=pass;SslMode=Required;"

// Connection pooling
"Server=localhost;Database=myapp;User=root;Password=pass;Pooling=true;MinimumPoolSize=5;MaximumPoolSize=20;"

// From configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: builder.Configuration.GetConnectionString("FlaggyDb")
    );
});
```

### Database Schema

The following tables are created automatically:

#### feature_flags table

```sql
CREATE TABLE feature_flags (
    `key` VARCHAR(255) PRIMARY KEY,
    is_enabled BOOLEAN NOT NULL DEFAULT FALSE,
    `value` TEXT NULL,
    description TEXT NULL,
    created_at DATETIME NULL,
    updated_at DATETIME NULL
);
```

#### users table

```sql
CREATE TABLE users (
    username VARCHAR(255) PRIMARY KEY,
    password_hash VARCHAR(255) NOT NULL,
    email VARCHAR(255) NULL,
    created_at DATETIME NULL
);
```

#### flaggy_migrations table

```sql
CREATE TABLE flaggy_migrations (
    id INT AUTO_INCREMENT PRIMARY KEY,
    version INT NOT NULL UNIQUE,
    description VARCHAR(500) NOT NULL,
    applied_at DATETIME NOT NULL
);
```

See [Auto Migration](auto-migration.md) for more details on schema management.

## PostgreSQL Provider

The PostgreSQL provider provides robust storage with automatic migration support and PostgreSQL-specific optimizations.

### Features

- Production-ready PostgreSQL support
- Automatic database migration
- Case-sensitive naming conventions
- User management with BCrypt password hashing
- Transaction support

### Installation

```bash
dotnet add package Flaggy
dotnet add package Flaggy.Provider.PostgreSQL
```

### Configuration

```csharp
using Flaggy.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Basic configuration
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "Host=localhost;Database=myapp;Username=postgres;Password=pass"
    );
});

// Full configuration with all options
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "Host=localhost;Database=myapp;Username=postgres;Password=pass",
        tableName: "feature_flags",        // optional
        userTableName: "users",            // optional
        autoMigrate: true                  // optional
    );
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});

var app = builder.Build();
app.Run();
```

### Connection String Examples

```csharp
// Basic connection
"Host=localhost;Database=myapp;Username=postgres;Password=pass"

// With port
"Host=localhost;Port=5432;Database=myapp;Username=postgres;Password=pass"

// SSL connection
"Host=localhost;Database=myapp;Username=postgres;Password=pass;SSL Mode=Require"

// Connection pooling
"Host=localhost;Database=myapp;Username=postgres;Password=pass;Pooling=true;Minimum Pool Size=5;Maximum Pool Size=20"

// From configuration
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: builder.Configuration.GetConnectionString("FlaggyDb")
    );
});
```

### Database Schema

The following tables are created automatically:

#### feature_flags table

```sql
CREATE TABLE feature_flags (
    key VARCHAR(255) PRIMARY KEY,
    is_enabled BOOLEAN NOT NULL DEFAULT FALSE,
    value TEXT NULL,
    description TEXT NULL,
    created_at TIMESTAMP NULL,
    updated_at TIMESTAMP NULL
);
```

#### users table

```sql
CREATE TABLE users (
    username VARCHAR(255) PRIMARY KEY,
    password_hash VARCHAR(255) NOT NULL,
    email VARCHAR(255) NULL,
    created_at TIMESTAMP NULL
);
```

#### flaggy_migrations table

```sql
CREATE TABLE flaggy_migrations (
    id SERIAL PRIMARY KEY,
    version INT NOT NULL UNIQUE,
    description VARCHAR(500) NOT NULL,
    applied_at TIMESTAMP NOT NULL
);
```

Note: PostgreSQL uses lowercase, snake_case naming conventions for columns.

## MS SQL Server Provider

The MS SQL Server provider offers enterprise-grade storage with automatic migration and full SQL Server feature support.

### Features

- Production-ready SQL Server support
- Automatic database migration
- User management with BCrypt password hashing
- Transaction support
- SQL Server-specific optimizations

### Installation

```bash
dotnet add package Flaggy
dotnet add package Flaggy.Provider.MsSql
```

### Configuration

```csharp
using Flaggy.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Basic configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMsSql(
        connectionString: "Server=localhost;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True"
    );
});

// Full configuration with all options
builder.Services.AddFlaggy(options =>
{
    options.UseMsSql(
        connectionString: "Server=localhost;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True",
        tableName: "feature_flags",        // optional
        userTableName: "users",            // optional
        autoMigrate: true                  // optional
    );
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});

var app = builder.Build();
app.Run();
```

### Connection String Examples

```csharp
// SQL Server Authentication
"Server=localhost;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True"

// Windows Authentication
"Server=localhost;Database=myapp;Integrated Security=True;TrustServerCertificate=True"

// Named instance
"Server=localhost\\SQLEXPRESS;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True"

// With encryption
"Server=localhost;Database=myapp;User Id=sa;Password=pass;Encrypt=True;TrustServerCertificate=False"

// Azure SQL Database
"Server=tcp:myserver.database.windows.net,1433;Database=myapp;User ID=admin;Password=pass;Encrypt=True"

// From configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMsSql(
        connectionString: builder.Configuration.GetConnectionString("FlaggyDb")
    );
});
```

### Database Schema

The following tables are created automatically:

#### feature_flags table

```sql
CREATE TABLE feature_flags (
    [key] NVARCHAR(255) PRIMARY KEY,
    is_enabled BIT NOT NULL DEFAULT 0,
    [value] NVARCHAR(MAX) NULL,
    description NVARCHAR(MAX) NULL,
    created_at DATETIME NULL,
    updated_at DATETIME NULL
);
```

#### users table

```sql
CREATE TABLE users (
    username NVARCHAR(255) PRIMARY KEY,
    password_hash NVARCHAR(255) NOT NULL,
    email NVARCHAR(255) NULL,
    created_at DATETIME NULL
);
```

#### flaggy_migrations table

```sql
CREATE TABLE flaggy_migrations (
    id INT IDENTITY(1,1) PRIMARY KEY,
    version INT NOT NULL UNIQUE,
    description NVARCHAR(500) NOT NULL,
    applied_at DATETIME NOT NULL
);
```

## MongoDB Provider

The MongoDB provider offers NoSQL storage with automatic collection creation and index management. Perfect for applications already using MongoDB or those requiring flexible schema.

### Features

- Production-ready MongoDB support
- Automatic collection creation and migration
- Unique indexes on key fields
- User management with BCrypt password hashing
- Flexible document structure
- High scalability

### Installation

```bash
dotnet add package Flaggy
dotnet add package Flaggy.Provider.MongoDB
```

### Configuration

#### Basic Configuration

```csharp
using Flaggy.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Basic configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        connectionString: "mongodb://localhost:27017",
        databaseName: "flaggy_db"
    );
});
```

#### Full Configuration

```csharp
using Flaggy.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Full configuration with all options
builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        connectionString: "mongodb://localhost:27017",
        databaseName: "flaggy_db",
        collectionName: "feature_flags",        // optional
        userCollectionName: "users",              // optional
        autoMigrate: true                         // optional
    );
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});

var app = builder.Build();
app.Run();
```

#### Using IMongoDatabase Instance

If you already have an `IMongoDatabase` instance configured:

```csharp
using Flaggy.Extensions;
using MongoDB.Driver;

var client = new MongoClient("mongodb://localhost:27017");
var database = client.GetDatabase("flaggy_db");

builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(database);
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});
```

### Connection String Examples

```csharp
// Basic connection
"mongodb://localhost:27017"

// With authentication
"mongodb://username:password@localhost:27017"

// With database name
"mongodb://localhost:27017/flaggy_db"

// Replica set
"mongodb://host1:27017,host2:27017,host3:27017/flaggy_db?replicaSet=myReplicaSet"

// With SSL/TLS
"mongodb://localhost:27017/?ssl=true"

// Connection string with options
"mongodb://localhost:27017/?maxPoolSize=100&minPoolSize=10"

// From configuration
builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        connectionString: builder.Configuration.GetConnectionString("MongoDB"),
        databaseName: "flaggy_db"
    );
});
```

### Database Schema

MongoDB uses collections instead of tables. Collections and indexes are created automatically:

#### feature_flags collection

```javascript
{
  "_id": ObjectId("..."),
  "key": "feature-name",           // unique index
  "is_enabled": true,
  "value": "optional-value",
  "description": "Feature description",
  "created_at": ISODate("2025-01-15T10:30:00Z"),
  "updated_at": ISODate("2025-01-15T12:45:00Z")
}
```

#### users collection

```javascript
{
  "_id": ObjectId("..."),
  "username": "admin",             // unique index
  "password_hash": "$2a$12$...",
  "email": "admin@example.com",
  "created_at": ISODate("2025-01-15T10:30:00Z"),
  "updated_at": ISODate("2025-01-15T12:45:00Z")
}
```

#### flaggy_migrations collection

```javascript
{
  "_id": ObjectId("..."),
  "version": 1,                    // unique index
  "description": "Initial database setup",
  "applied_at": ISODate("2025-01-15T10:30:00Z")
}
```

### Indexes

The following indexes are created automatically:

- **feature_flags**: Unique index on `key` field
- **users**: Unique index on `username` field
- **flaggy_migrations**: Unique index on `version` field

### MongoDB-Specific Features

#### Custom Collection Names

```csharp
builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        connectionString: "mongodb://localhost:27017",
        databaseName: "myapp",
        collectionName: "app_feature_flags",
        userCollectionName: "app_users"
    );
});
```

#### Using Existing Database

```csharp
// Reuse existing MongoDB connection
var client = new MongoClient("mongodb://localhost:27017");
var database = client.GetDatabase("existing_database");

builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        database,
        collectionName: "feature_flags",
        userCollectionName: "users"
    );
});
```

### Best Practices

1. **Connection Pooling**: MongoDB driver handles connection pooling automatically
2. **Indexes**: Unique indexes are created automatically - don't create them manually
3. **Collections**: Collections are created on first use if they don't exist
4. **Transactions**: Use MongoDB transactions for complex operations (MongoDB 4.0+)
5. **Replica Sets**: Use replica set connection strings for high availability

### Docker Setup

```bash
# Run MongoDB with Docker
docker run -d \
  --name flaggy-mongodb \
  -p 27017:27017 \
  -e MONGO_INITDB_DATABASE=flaggy_db \
  mongo:7

# Or use docker-compose
docker-compose up -d mongodb
```

### Troubleshooting

#### Connection Issues

```csharp
// Check connection string format
"mongodb://localhost:27017"  // ✅ Correct
"mongodb://localhost"        // ❌ Missing port
"localhost:27017"            // ❌ Missing protocol
```

#### Index Conflicts

If you see duplicate key errors, ensure:
- Collections are empty before first migration
- Or delete existing collections to start fresh

#### Migration Issues

If migrations fail:
1. Check MongoDB logs
2. Verify database permissions
3. Ensure collections don't have conflicting indexes

## Custom Provider

You can create your own provider by implementing the `IFeatureFlagProvider` interface.

### IFeatureFlagProvider Interface

```csharp
using Flaggy.Abstractions;
using Flaggy.Models;

public interface IFeatureFlagProvider
{
    Task<FeatureFlag?> GetFlagAsync(string key, CancellationToken cancellationToken = default);
    Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default);
    Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default);
    Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default);
    Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default);
}
```

### Example: MongoDB Provider

```csharp
using Flaggy.Abstractions;
using Flaggy.Models;
using MongoDB.Driver;

public class MongoDbFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly IMongoCollection<FeatureFlag> _collection;

    public MongoDbFeatureFlagProvider(string connectionString, string databaseName)
    {
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);
        _collection = database.GetCollection<FeatureFlag>("feature_flags");
    }

    public async Task<FeatureFlag?> GetFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        var filter = Builders<FeatureFlag>.Filter.Eq(f => f.Key, key);
        return await _collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default)
    {
        return await _collection.Find(_ => true).ToListAsync(cancellationToken);
    }

    public async Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        try
        {
            flag.CreatedAt = DateTime.UtcNow;
            flag.UpdatedAt = DateTime.UtcNow;
            await _collection.InsertOneAsync(flag, cancellationToken: cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        try
        {
            flag.UpdatedAt = DateTime.UtcNow;
            var filter = Builders<FeatureFlag>.Filter.Eq(f => f.Key, flag.Key);
            var result = await _collection.ReplaceOneAsync(filter, flag, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var filter = Builders<FeatureFlag>.Filter.Eq(f => f.Key, key);
            var result = await _collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }
        catch
        {
            return false;
        }
    }
}
```

### Usage

```csharp
using Flaggy.Extensions;

builder.Services.AddFlaggy(
    new MongoDbFeatureFlagProvider(
        connectionString: "mongodb://localhost:27017",
        databaseName: "myapp"
    )
);
```

## Provider Comparison

### Performance

| Provider | Read Speed | Write Speed | Scalability | Best Use Case |
|----------|-----------|-------------|-------------|---------------|
| InMemory | Fastest | Fast | Single instance | Development, Testing |
| MySQL | Fast | Fast | High | Production, Web apps |
| PostgreSQL | Fast | Fast | Very High | Production, Enterprise |
| MS SQL Server | Fast | Fast | Very High | Production, Enterprise |
| MongoDB | Fast | Fast | Very High | Production, NoSQL apps |

### Features Comparison

| Feature | InMemory | MySQL | PostgreSQL | MS SQL | MongoDB |
|---------|----------|-------|------------|---------|---------|
| Auto-Migration | N/A | Yes | Yes | Yes | Yes |
| User Management | Yes | Yes | Yes | Yes | Yes |
| Transactions | No | Yes | Yes | Yes | Yes (4.0+) |
| JSON Persistence | Yes | N/A | N/A | N/A | Native |
| Distributed Cache | No | Yes (with Redis) | Yes (with Redis) | Yes (with Redis) | Yes (with Redis) |
| Production Ready | No | Yes | Yes | Yes | Yes |

## Switching Providers

Switching between providers is straightforward. Here's how to migrate from InMemory to MySQL:

### Before (InMemory)

```csharp
using Flaggy.Extensions;
using Flaggy.Providers;

builder.Services.AddFlaggy(new InMemoryFeatureFlagProvider());
```

### After (MySQL)

```csharp
using Flaggy.Extensions;

builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: "Server=localhost;Database=myapp;User=root;Password=pass;"
    );
});
```

### Migration Steps

1. Export flags from InMemory provider (JSON file)
2. Install the new provider package
3. Update service configuration
4. Import flags to the new provider (optional - use seeding)

Example migration script:

```csharp
// Read from JSON file
var json = File.ReadAllText("flaggy-flags.json");
var flags = JsonSerializer.Deserialize<List<FeatureFlag>>(json);

// Seed to new provider
await app.SeedFeatureFlagsAsync(flags.ToArray());
```

## Configuration Best Practices

### 1. Use Connection Strings from Configuration

```csharp
// appsettings.json
{
  "ConnectionStrings": {
    "FlaggyDb": "Server=localhost;Database=myapp;User=root;Password=pass;"
  }
}

// Program.cs
builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: builder.Configuration.GetConnectionString("FlaggyDb")
    );
});
```

### 2. Environment-Specific Providers

```csharp
if (builder.Environment.IsDevelopment())
{
    // Use InMemory for development
    builder.Services.AddFlaggy(new InMemoryFeatureFlagProvider());
}
else
{
    // Use database for production
    builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: builder.Configuration.GetConnectionString("FlaggyDb")
    );
});
}
```

### 3. Custom Table Names

```csharp
// Use custom table names to avoid conflicts
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: connectionString,
        tableName: "app_feature_flags",
        userTableName: "app_flaggy_users"
    );
});
```

### 4. Disable Auto-Migration for Production

```csharp
// Disable auto-migration and run migrations manually
builder.Services.AddFlaggy(options =>
{
    options.UseMySQL(
        connectionString: connectionString,
        autoMigrate: false
    );
});
```

## Related Topics

- [Caching](caching.md) - Configure MemoryCache or Redis for better performance
- [Auto Migration](auto-migration.md) - Understanding automatic database schema management
- [User Management](user-management.md) - Managing dashboard users with providers
- [Dashboard](dashboard.md) - Using the web UI with different providers
