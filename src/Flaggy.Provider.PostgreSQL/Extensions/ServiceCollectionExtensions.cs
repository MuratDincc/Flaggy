using Flaggy.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Flaggy.Provider.PostgreSQL.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFlaggyPostgreSql(
        this IServiceCollection services,
        string connectionString,
        string tableName = "feature_flags",
        string userTableName = "users",
        TimeSpan? cacheExpiration = null,
        bool autoMigrate = true)
    {
        var provider = new PostgreSqlFeatureFlagProvider(connectionString, tableName, autoMigrate);
        var userProvider = new PostgreSqlUserProvider(connectionString, userTableName, autoMigrate);

        services.AddFlaggy(options =>
        {
            options.Provider = provider;
            options.UserProvider = userProvider;
            options.CacheExpiration = cacheExpiration;
        });

        return services;
    }

    public static IServiceCollection AddFlaggyPostgreSql(
        this IServiceCollection services,
        Action<PostgreSqlFlaggyOptions> configure)
    {
        var options = new PostgreSqlFlaggyOptions();
        configure(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException("ConnectionString must be configured");
        }

        return services.AddFlaggyPostgreSql(
            options.ConnectionString,
            options.TableName ?? "feature_flags",
            options.UserTableName ?? "users",
            options.CacheExpiration,
            options.AutoMigrate);
    }
}

public class PostgreSqlFlaggyOptions
{
    public string? ConnectionString { get; set; }
    public string? TableName { get; set; }
    public string? UserTableName { get; set; }
    public TimeSpan? CacheExpiration { get; set; }
    public bool AutoMigrate { get; set; } = true;
}
