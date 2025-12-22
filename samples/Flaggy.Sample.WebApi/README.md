# Flaggy Sample Web API

This sample project demonstrates how to use Flaggy feature flag library in an ASP.NET Core Web API application.

## Features Demonstrated

- PostgreSQL provider with automatic migrations
- MongoDB provider with automatic migrations
- Feature flag seeding at startup
- Multiple flag types (boolean, string, integer, double)
- Flag management via UI dashboard
- Default values and fallback behavior
- Cache management endpoints

## Prerequisites

- .NET 9.0 SDK
- PostgreSQL 12+ (or MySQL/MS SQL Server/MongoDB)

## Quick Start

### 1. Setup PostgreSQL

```bash
# Using Docker
docker run --name flaggy-postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=flaggy_sample \
  -p 5432:5432 \
  -d postgres:16

# Or using existing PostgreSQL instance
# Create database: CREATE DATABASE flaggy_sample;
```

### 2. Update Connection String (Optional)

Edit `appsettings.Development.json` if needed:

```json
{
  "ConnectionStrings": {
    "PostgreSQL": "Host=localhost;Database=flaggy_sample;Username=postgres;Password=postgres"
  }
}
```

### 3. Run the Application

```bash
cd samples/Flaggy.Sample.WebApi
dotnet run
```

The application will:
- Automatically create database tables (auto-migration)
- Seed initial feature flags
- Create default admin user (username: admin, password: admin)
- Start the web API at https://localhost:5001

### 4. Access the Dashboard

Open your browser and navigate to:
```
https://localhost:5001/flaggy
```

Login credentials:
- Username: `admin`
- Password: `admin`

## Available Endpoints

### Feature Flag Examples

| Endpoint | Description |
|----------|-------------|
| `GET /weatherforecast` | Uses `extended-forecast` flag to return 5 or 10 days |
| `GET /users/max-limit` | Uses `max-users` flag value (default: 100) |
| `GET /products/discount` | Uses `discount-rate` flag value (default: 0.0) |
| `GET /welcome` | Uses `welcome-message` flag value |

### API Management

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/flags` | GET | Get all feature flags with performance info |
| `/api/flags/{key}` | GET | Get specific flag details |
| `/api/cache/refresh` | POST | Manually refresh cache |

### Dashboard

| Endpoint | Description |
|----------|-------------|
| `/flaggy` | Feature flags management UI |
| `/flaggy/users` | User management UI |

## Switching Providers

### MySQL

Uncomment the MySQL configuration in `Program.cs`:

```csharp
builder.Services.AddFlaggyMySql(
    connectionString: connectionString,
    tableName: "feature_flags",
    userTableName: "users",
    cacheExpiration: TimeSpan.FromMinutes(5),
    autoMigrate: true
);
```

### MongoDB

Uncomment the MongoDB configuration in `Program.cs`:

```csharp
var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDB")
    ?? "mongodb://localhost:27017";
var mongoDatabaseName = "flaggy_sample";
builder.Services.AddFlaggy(options =>
{
    options.UseMongoDb(
        connectionString: mongoConnectionString,
        databaseName: mongoDatabaseName,
        collectionName: "feature_flags",
        userCollectionName: "users",
        autoMigrate: true);
    options.UseMemoryCache(TimeSpan.FromMinutes(5));
});
```

Start MongoDB with Docker:
```bash
docker run --name flaggy-mongodb -p 27017:27017 -d mongo:7
```

Or use docker-compose:
```bash
docker-compose up -d mongodb
```

### InMemory (Development)

For development without a database:

```csharp
builder.Services.AddFlaggy(new InMemoryFeatureFlagProvider());
```

This uses a JSON file (`flaggy-flags.json`) for persistence.

## Initial Flags

The following flags are automatically seeded on first run:

| Key | Enabled | Value | Description |
|-----|---------|-------|-------------|
| `extended-forecast` | ✅ | - | Show 10-day forecast instead of 5-day |
| `max-users` | ✅ | 1000 | Maximum number of users allowed |
| `discount-rate` | ✅ | 0.15 | Current discount rate (15%) |
| `welcome-message` | ✅ | Welcome to... | Welcome message for users |
| `maintenance-mode` | ❌ | - | Enable maintenance mode |
| `new-checkout-flow` | ❌ | - | Enable new checkout flow |

## Testing the Flags

### 1. Test Boolean Flag

```bash
# Default: Returns 5-day forecast
curl https://localhost:5001/weatherforecast

# Go to dashboard and enable "extended-forecast"
# Now returns 10-day forecast
curl https://localhost:5001/weatherforecast
```

### 2. Test Value Flag

```bash
# Returns max users from flag (1000)
curl https://localhost:5001/users/max-limit

# Update "max-users" value in dashboard to "5000"
# Now returns 5000
curl https://localhost:5001/users/max-limit
```

### 3. Test Discount

```bash
# Returns 15% discount (from flag value 0.15)
curl https://localhost:5001/products/discount
# Response: {"originalPrice":100.0,"discountRate":0.15,"finalPrice":85.0}

# Disable "discount-rate" flag in dashboard
# Now returns 0% discount (default)
curl https://localhost:5001/products/discount
# Response: {"originalPrice":100.0,"discountRate":0.0,"finalPrice":100.0}
```

## Cache Behavior

First call to any endpoint:
1. Fetches from database
2. Stores in cache (5-minute expiration)
3. Subsequent calls use cache

Refresh cache manually:
```bash
curl -X POST https://localhost:5001/api/cache/refresh
```

## Database Tables/Collections

Auto-migration creates these tables/collections:

**For SQL databases (PostgreSQL, MySQL, MS SQL):**
- `feature_flags` - Stores feature flags
- `users` - Stores dashboard users (BCrypt hashed passwords)
- `flaggy_migrations` - Tracks database schema version

**For MongoDB:**
- `feature_flags` collection - Stores feature flags
- `users` collection - Stores dashboard users (BCrypt hashed passwords)
- `flaggy_migrations` collection - Tracks database schema version

## Troubleshooting

### Connection Failed

If PostgreSQL connection fails:
1. Verify PostgreSQL is running: `docker ps`
2. Check connection string in `appsettings.json`
3. Ensure database exists: `flaggy_sample`

### Migration Errors

If migration fails:
1. Check database permissions
2. Try manual migration by setting `autoMigrate: false`
3. Check logs for detailed error messages

### Port Already in Use

If port 5001 is taken, update `launchSettings.json` or use:
```bash
dotnet run --urls="https://localhost:5555"
```

## Learn More

- [Flaggy Documentation](../../docs/index.md)
- [Getting Started Guide](../../docs/getting-started/introduction.md)
- [Examples](../../docs/examples/basic-examples.md)
- [API Reference](../../docs/api-reference/feature-flag-service.md)
