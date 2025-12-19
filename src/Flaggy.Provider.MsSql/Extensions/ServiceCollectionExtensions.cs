using Flaggy.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Flaggy.Provider.MsSql.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFlaggyMsSql(
        this IServiceCollection services,
        string connectionString,
        string tableName = "feature_flags",
        string userTableName = "users",
        TimeSpan? cacheExpiration = null,
        bool autoMigrate = true)
    {
        var provider = new MsSqlFeatureFlagProvider(connectionString, tableName, autoMigrate);
        var userProvider = new MsSqlUserProvider(connectionString, userTableName, autoMigrate);

        services.AddFlaggy(options =>
        {
            options.Provider = provider;
            options.UserProvider = userProvider;
            options.CacheExpiration = cacheExpiration;
        });

        return services;
    }

    public static IServiceCollection AddFlaggyMsSql(
        this IServiceCollection services,
        Action<MsSqlFlaggyOptions> configure)
    {
        var options = new MsSqlFlaggyOptions();
        configure(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException("ConnectionString must be configured");
        }

        return services.AddFlaggyMsSql(
            options.ConnectionString,
            options.TableName ?? "feature_flags",
            options.UserTableName ?? "users",
            options.CacheExpiration,
            options.AutoMigrate);
    }
}

public class MsSqlFlaggyOptions
{
    public string? ConnectionString { get; set; }
    public string? TableName { get; set; }
    public string? UserTableName { get; set; }
    public TimeSpan? CacheExpiration { get; set; }
    public bool AutoMigrate { get; set; } = true;
}
