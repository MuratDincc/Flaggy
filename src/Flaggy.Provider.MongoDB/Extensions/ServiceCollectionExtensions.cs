using System;
using Flaggy.Extensions;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Flaggy.Provider.MongoDB.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFlaggyMongoDb(
        this IServiceCollection services,
        string connectionString,
        string databaseName,
        string collectionName = "feature_flags",
        string userCollectionName = "users",
        TimeSpan? cacheExpiration = null,
        bool autoMigrate = true)
    {
        var provider = new MongoDbFeatureFlagProvider(connectionString, databaseName, collectionName, autoMigrate);
        var userProvider = new MongoDbUserProvider(connectionString, databaseName, userCollectionName, autoMigrate);

        services.AddFlaggy(options =>
        {
            options.Provider = provider;
            options.UserProvider = userProvider;
            options.CacheExpiration = cacheExpiration;
        });

        return services;
    }

    public static IServiceCollection AddFlaggyMongoDb(
        this IServiceCollection services,
        IMongoDatabase database,
        string collectionName = "feature_flags",
        string userCollectionName = "users",
        TimeSpan? cacheExpiration = null,
        bool autoMigrate = true)
    {
        var provider = new MongoDbFeatureFlagProvider(database, collectionName, autoMigrate);
        var userProvider = new MongoDbUserProvider(database, userCollectionName, autoMigrate);

        services.AddFlaggy(options =>
        {
            options.Provider = provider;
            options.UserProvider = userProvider;
            options.CacheExpiration = cacheExpiration;
        });

        return services;
    }

    public static IServiceCollection AddFlaggyMongoDb(
        this IServiceCollection services,
        Action<MongoDbFlaggyOptions> configure)
    {
        var options = new MongoDbFlaggyOptions();
        configure(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString) && options.Database == null)
        {
            throw new InvalidOperationException("Either ConnectionString and DatabaseName, or Database must be configured");
        }

        if (options.Database != null)
        {
            return services.AddFlaggyMongoDb(
                options.Database,
                options.CollectionName ?? "feature_flags",
                options.UserCollectionName ?? "users",
                options.CacheExpiration,
                options.AutoMigrate);
        }

        if (string.IsNullOrWhiteSpace(options.DatabaseName))
        {
            throw new InvalidOperationException("DatabaseName must be configured when using ConnectionString");
        }

        return services.AddFlaggyMongoDb(
            options.ConnectionString!,
            options.DatabaseName,
            options.CollectionName ?? "feature_flags",
            options.UserCollectionName ?? "users",
            options.CacheExpiration,
            options.AutoMigrate);
    }
}

public class MongoDbFlaggyOptions
{
    public string? ConnectionString { get; set; }
    public string? DatabaseName { get; set; }
    public IMongoDatabase? Database { get; set; }
    public string? CollectionName { get; set; }
    public string? UserCollectionName { get; set; }
    public TimeSpan? CacheExpiration { get; set; }
    public bool AutoMigrate { get; set; } = true;
}

