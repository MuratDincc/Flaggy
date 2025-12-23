using System.Linq;
using Flaggy.Abstractions;
using Flaggy.Caching;
using Flaggy.Enums;
using Flaggy.Providers;
using Flaggy.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Flaggy.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFlaggy(
        this IServiceCollection services,
        Action<FlaggyOptions> configure)
    {
        var options = new FlaggyOptions();
        configure(options);

        // Auto-create providers based on DatabaseProvider if not manually set
        if (options.Provider == null && options.DatabaseProvider.HasValue)
        {
            CreateProvidersFromDatabaseType(options);
        }

        if (options.Provider == null)
        {
            throw new InvalidOperationException(
                "Feature flag provider must be configured. Use UseInMemory(), UsePostgreSQL(), UseMySQL(), UseMsSql(), or UseMongoDb() in the configuration.");
        }

        // Register provider
        services.AddSingleton(options.Provider);

        // Register user provider (default to InMemoryUserProvider if not specified)
        if (options.UserProvider != null)
        {
            services.AddSingleton(options.UserProvider);
        }
        else
        {
            services.AddSingleton<IUserProvider>(new InMemoryUserProvider());
        }

        // Register cache based on CachingProvider option
        if (options.Cache != null)
        {
            services.AddSingleton(options.Cache);
        }
        else if (options.CachingProvider.HasValue)
        {
            RegisterCacheProvider(services, options);
        }
        else
        {
            // Default: Use IMemoryCache
            services.AddMemoryCache();
            services.AddSingleton<IFeatureFlagCache>(sp =>
            {
                var memoryCache = sp.GetRequiredService<IMemoryCache>();
                return new MemoryCacheFeatureFlagCache(memoryCache, options.CacheExpiration);
            });
        }

        // Register service
        services.AddSingleton<IFeatureFlagService>(sp =>
        {
            var provider = sp.GetRequiredService<IFeatureFlagProvider>();
            var cache = sp.GetRequiredService<IFeatureFlagCache>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<FeatureFlagService>>();
            return new FeatureFlagService(provider, cache, logger, options.CacheExpiration);
        });

        // Register aspect-oriented support if enabled
        // Note: Actual service scanning will happen when FinalizeAspectOrientedServices() is called
        if (options.EnableAspectOriented)
        {
            RegisterAspectOrientedSupport(services);
        }

        return services;
    }

    private static void CreateProvidersFromDatabaseType(FlaggyOptions options)
    {
        switch (options.DatabaseProvider)
        {
            case Enums.DatabaseProvider.InMemory:
                // Already handled in UseInMemory()
                break;

            case Enums.DatabaseProvider.PostgreSQL:
                CreatePostgreSqlProviders(options);
                break;

            case Enums.DatabaseProvider.MySQL:
                CreateMySqlProviders(options);
                break;

            case Enums.DatabaseProvider.MsSql:
                CreateMsSqlProviders(options);
                break;

            case Enums.DatabaseProvider.MongoDB:
                CreateMongoDbProviders(options);
                break;
        }
    }

    private static void CreatePostgreSqlProviders(FlaggyOptions options)
    {
        try
        {
            var assembly = System.Reflection.Assembly.Load("Flaggy.Provider.PostgreSQL");
            var providerType = assembly.GetType("Flaggy.Provider.PostgreSQL.PostgreSqlFeatureFlagProvider");
            var userProviderType = assembly.GetType("Flaggy.Provider.PostgreSQL.PostgreSqlUserProvider");

            if (providerType == null || userProviderType == null)
                throw new InvalidOperationException("PostgreSQL provider types not found in assembly");

            options.Provider = (IFeatureFlagProvider)Activator.CreateInstance(
                providerType,
                options.ConnectionString,
                options.TableName,
                options.AutoMigrate)!;

            options.UserProvider = (IUserProvider)Activator.CreateInstance(
                userProviderType,
                options.ConnectionString,
                options.UserTableName,
                options.AutoMigrate)!;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to create PostgreSQL providers. Make sure you have installed the 'Flaggy.Provider.PostgreSQL' NuGet package.", ex);
        }
    }

    private static void CreateMySqlProviders(FlaggyOptions options)
    {
        try
        {
            var assembly = System.Reflection.Assembly.Load("Flaggy.Provider.MySQL");
            var providerType = assembly.GetType("Flaggy.Provider.MySQL.MySqlFeatureFlagProvider");
            var userProviderType = assembly.GetType("Flaggy.Provider.MySQL.MySqlUserProvider");

            if (providerType == null || userProviderType == null)
                throw new InvalidOperationException("MySQL provider types not found in assembly");

            options.Provider = (IFeatureFlagProvider)Activator.CreateInstance(
                providerType,
                options.ConnectionString,
                options.TableName,
                options.AutoMigrate)!;

            options.UserProvider = (IUserProvider)Activator.CreateInstance(
                userProviderType,
                options.ConnectionString,
                options.UserTableName,
                options.AutoMigrate)!;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to create MySQL providers. Make sure you have installed the 'Flaggy.Provider.MySQL' NuGet package.", ex);
        }
    }

    private static void CreateMsSqlProviders(FlaggyOptions options)
    {
        try
        {
            var assembly = System.Reflection.Assembly.Load("Flaggy.Provider.MsSql");
            var providerType = assembly.GetType("Flaggy.Provider.MsSql.MsSqlFeatureFlagProvider");
            var userProviderType = assembly.GetType("Flaggy.Provider.MsSql.MsSqlUserProvider");

            if (providerType == null || userProviderType == null)
                throw new InvalidOperationException("MsSql provider types not found in assembly");

            options.Provider = (IFeatureFlagProvider)Activator.CreateInstance(
                providerType,
                options.ConnectionString,
                options.TableName,
                options.AutoMigrate)!;

            options.UserProvider = (IUserProvider)Activator.CreateInstance(
                userProviderType,
                options.ConnectionString,
                options.UserTableName,
                options.AutoMigrate)!;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to create MsSql providers. Make sure you have installed the 'Flaggy.Provider.MsSql' NuGet package.", ex);
        }
    }

    private static void CreateMongoDbProviders(FlaggyOptions options)
    {
        try
        {
            var assembly = System.Reflection.Assembly.Load("Flaggy.Provider.MongoDB");
            var providerType = assembly.GetType("Flaggy.Provider.MongoDB.MongoDbFeatureFlagProvider");
            var userProviderType = assembly.GetType("Flaggy.Provider.MongoDB.MongoDbUserProvider");

            if (providerType == null || userProviderType == null)
                throw new InvalidOperationException("MongoDB provider types not found in assembly");

            // MongoDB için IMongoDatabase instance kullanılıyorsa
            if (options.MongoDatabase != null)
            {
                // IMongoDatabase tipini kontrol et
                var mongoDbType = options.MongoDatabase.GetType();
                var expectedType = System.Reflection.Assembly.Load("MongoDB.Driver")
                    .GetType("MongoDB.Driver.IMongoDatabase");

                if (expectedType != null && !expectedType.IsAssignableFrom(mongoDbType))
                {
                    throw new InvalidOperationException(
                        "MongoDatabase must be an instance of IMongoDatabase from MongoDB.Driver");
                }

                options.Provider = (IFeatureFlagProvider)Activator.CreateInstance(
                    providerType,
                    options.MongoDatabase,
                    options.CollectionName ?? options.TableName,
                    options.AutoMigrate)!;

                options.UserProvider = (IUserProvider)Activator.CreateInstance(
                    userProviderType,
                    options.MongoDatabase,
                    options.UserCollectionName ?? options.UserTableName,
                    options.AutoMigrate)!;
            }
            else
            {
                // Connection string ve database name kullanılıyorsa
                if (string.IsNullOrWhiteSpace(options.ConnectionString))
                    throw new InvalidOperationException("MongoDB connection string is required");
                if (string.IsNullOrWhiteSpace(options.MongoDatabaseName))
                    throw new InvalidOperationException("MongoDB database name is required");

                options.Provider = (IFeatureFlagProvider)Activator.CreateInstance(
                    providerType,
                    options.ConnectionString,
                    options.MongoDatabaseName,
                    options.CollectionName ?? options.TableName,
                    options.AutoMigrate)!;

                options.UserProvider = (IUserProvider)Activator.CreateInstance(
                    userProviderType,
                    options.ConnectionString,
                    options.MongoDatabaseName,
                    options.UserCollectionName ?? options.UserTableName,
                    options.AutoMigrate)!;
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to create MongoDB providers. Make sure you have installed the 'Flaggy.Provider.MongoDB' NuGet package.", ex);
        }
    }

    private static void RegisterCacheProvider(IServiceCollection services, FlaggyOptions options)
    {
        switch (options.CachingProvider)
        {
            case Enums.CachingProvider.Memory:
                services.AddMemoryCache();
                services.AddSingleton<IFeatureFlagCache>(sp =>
                {
                    var memoryCache = sp.GetRequiredService<IMemoryCache>();
                    return new MemoryCacheFeatureFlagCache(memoryCache, options.CacheExpiration);
                });
                break;

            case Enums.CachingProvider.Redis:
                if (string.IsNullOrWhiteSpace(options.RedisConnectionString))
                {
                    throw new ArgumentException(
                        "Redis connection string is required when using Redis caching provider. Use UseRedisCache() method.",
                        nameof(options.RedisConnectionString));
                }

                try
                {
                    var connection = ConnectionMultiplexer.Connect(options.RedisConnectionString);
                    services.AddSingleton<IConnectionMultiplexer>(connection);
                    services.AddSingleton<IFeatureFlagCache>(sp =>
                    {
                        var conn = sp.GetRequiredService<IConnectionMultiplexer>();
                        return new RedisCacheFeatureFlagCache(conn, options.CacheExpiration, options.RedisDatabase);
                    });
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Failed to create Redis connection. Connection string: '{options.RedisConnectionString}'. " +
                        $"Error: {ex.Message}", ex);
                }
                break;
        }
    }

    public static IServiceCollection AddFlaggy(
        this IServiceCollection services,
        IFeatureFlagProvider provider,
        TimeSpan? cacheExpiration = null)
    {
        return services.AddFlaggy(options =>
        {
            options.Provider = provider;
            options.CacheExpiration = cacheExpiration;
        });
    }

    /// <summary>
    /// Adds Flaggy with specified caching provider
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="provider">The feature flag provider</param>
    /// <param name="cachingProvider">The caching provider to use (Memory or Redis)</param>
    /// <param name="cacheExpiration">Cache expiration time (default: 5 minutes)</param>
    /// <param name="redisConnectionString">Redis connection string (required when cachingProvider is Redis)</param>
    /// <param name="redisDatabase">Redis database number (default: 0)</param>
    public static IServiceCollection AddFlaggy(
        this IServiceCollection services,
        IFeatureFlagProvider provider,
        CachingProvider cachingProvider,
        TimeSpan? cacheExpiration = null,
        string? redisConnectionString = null,
        int redisDatabase = 0)
    {
        if (provider == null)
            throw new ArgumentNullException(nameof(provider));

        // Register provider
        services.AddSingleton(provider);

        // Register cache based on provider type
        switch (cachingProvider)
        {
            case CachingProvider.Memory:
                services.AddMemoryCache();
                services.AddSingleton<IFeatureFlagCache>(sp =>
                {
                    var memoryCache = sp.GetRequiredService<IMemoryCache>();
                    return new MemoryCacheFeatureFlagCache(memoryCache, cacheExpiration);
                });
                break;

            case CachingProvider.Redis:
                if (string.IsNullOrWhiteSpace(redisConnectionString))
                {
                    throw new ArgumentException(
                        "Redis connection string is required when using Redis caching provider",
                        nameof(redisConnectionString));
                }

                try
                {
                    // Connect to Redis
                    var connection = ConnectionMultiplexer.Connect(redisConnectionString);

                    // Register the connection multiplexer
                    services.AddSingleton<IConnectionMultiplexer>(connection);

                    // Register Redis cache
                    services.AddSingleton<IFeatureFlagCache>(sp =>
                    {
                        var conn = sp.GetRequiredService<IConnectionMultiplexer>();
                        return new RedisCacheFeatureFlagCache(conn, cacheExpiration, redisDatabase);
                    });
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Failed to create Redis connection. Connection string: '{redisConnectionString}'. " +
                        $"Error: {ex.Message}. " +
                        $"Make sure Redis is running and the connection string format is correct. " +
                        $"Supported formats: 'localhost:6379', 'localhost:6379,password=pass', " +
                        $"'localhost:6379,user=username,password=pass'",
                        ex);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(cachingProvider), cachingProvider, "Unknown caching provider");
        }

        // Register service
        services.AddSingleton<IFeatureFlagService>(sp =>
        {
            var flagProvider = sp.GetRequiredService<IFeatureFlagProvider>();
            var cache = sp.GetRequiredService<IFeatureFlagCache>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<FeatureFlagService>>();
            return new FeatureFlagService(flagProvider, cache, logger, cacheExpiration);
        });

        return services;
    }

    private static void RegisterAspectOrientedSupport(IServiceCollection services)
    {
        try
        {
            // Load the Flaggy.AspectOriented assembly
            var assembly = System.Reflection.Assembly.Load("Flaggy.AspectOriented");
            var interceptorType = assembly.GetType("Flaggy.AspectOriented.Interceptors.IsEnabledInterceptor");

            if (interceptorType == null)
            {
                throw new InvalidOperationException(
                    "Aspect-oriented types not found. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.");
            }

            // Register interceptor
            // Create logger type
            var loggerGenericType = typeof(Microsoft.Extensions.Logging.ILogger<>).MakeGenericType(interceptorType);

            // Register interceptor with dependency injection
            services.AddScoped(interceptorType, sp =>
            {
                var featureFlagService = sp.GetRequiredService<IFeatureFlagService>();

                // Create logger using LoggerFactoryExtensions.CreateLogger<T> via reflection
                object? logger = null;
                var loggerFactory = sp.GetService<Microsoft.Extensions.Logging.ILoggerFactory>();
                if (loggerFactory != null)
                {
                    // Find CreateLogger<T> extension method
                    var loggerFactoryExtensionsType = typeof(Microsoft.Extensions.Logging.LoggerFactoryExtensions);
                    var createLoggerMethods = loggerFactoryExtensionsType.GetMethods()
                        .Where(m => m.Name == "CreateLogger" && m.IsGenericMethod && m.GetParameters().Length == 1)
                        .ToList();

                    var createLoggerMethod = createLoggerMethods.FirstOrDefault();
                    if (createLoggerMethod != null)
                    {
                        var genericMethod = createLoggerMethod.MakeGenericMethod(interceptorType);
                        logger = genericMethod.Invoke(null, new[] { loggerFactory });
                    }
                }

                // Find constructor - nullable reference types appear as non-nullable at runtime
                var constructors = interceptorType.GetConstructors();
                var constructor = constructors.FirstOrDefault(c =>
                {
                    var parameters = c.GetParameters();
                    return parameters.Length == 2 &&
                           parameters[0].ParameterType == typeof(IFeatureFlagService) &&
                           parameters[1].ParameterType == loggerGenericType;
                });

                if (constructor == null)
                {
                    throw new InvalidOperationException(
                        $"Constructor not found for {interceptorType.FullName}. Expected constructor with (IFeatureFlagService, {loggerGenericType.FullName}) parameters.");
                }

                // Invoke constructor - logger can be null (nullable parameter)
                var instance = constructor.Invoke(new object[] { featureFlagService, logger! });
                if (instance == null)
                {
                    throw new InvalidOperationException($"Failed to create instance of {interceptorType.FullName}");
                }
                return instance;
            });
        }
        catch (System.IO.FileNotFoundException)
        {
            throw new InvalidOperationException(
                "Failed to load Flaggy.AspectOriented assembly. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to register aspect-oriented support. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.", ex);
        }
    }

    /// <summary>
    /// Finalizes aspect-oriented service registration by scanning and wrapping services with [IsEnabled] attributes.
    /// Call this method after registering all your services that use aspect-oriented attributes.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for method chaining</returns>
    public static IServiceCollection FinalizeAspectOrientedServices(this IServiceCollection services)
    {
        try
        {
            // Load the Flaggy.AspectOriented assembly
            var assembly = System.Reflection.Assembly.Load("Flaggy.AspectOriented");
            var registrarType = assembly.GetType("Flaggy.AspectOriented.Services.AspectOrientedServiceRegistrar");

            if (registrarType == null)
            {
                throw new InvalidOperationException(
                    "Aspect-oriented registrar type not found. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.");
            }

            // Create and run the registrar to scan and wrap services
            var registrar = Activator.CreateInstance(registrarType, services);
            var registerMethod = registrarType.GetMethod("RegisterAspectOrientedServices");
            registerMethod?.Invoke(registrar, null);
        }
        catch (System.IO.FileNotFoundException)
        {
            throw new InvalidOperationException(
                "Failed to load Flaggy.AspectOriented assembly. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to finalize aspect-oriented services. Make sure you have installed the 'Flaggy.AspectOriented' NuGet package.", ex);
        }

        return services;
    }
}

public class FlaggyOptions
{
    public IFeatureFlagProvider? Provider { get; set; }
    public IFeatureFlagCache? Cache { get; set; }
    public IUserProvider? UserProvider { get; set; }
    public TimeSpan? CacheExpiration { get; set; }
    public CachingProvider? CachingProvider { get; set; }
    public string? RedisConnectionString { get; set; }
    public int RedisDatabase { get; set; } = 0;

    // Database configuration
    internal DatabaseProvider? DatabaseProvider { get; set; }
    internal string? ConnectionString { get; set; }
    internal string TableName { get; set; } = "feature_flags";
    internal string UserTableName { get; set; } = "users";
    internal bool AutoMigrate { get; set; } = true;

    // MongoDB specific configuration
    internal string? MongoDatabaseName { get; set; }
    internal string? CollectionName { get; set; }
    internal string? UserCollectionName { get; set; }
    internal object? MongoDatabase { get; set; } // IMongoDatabase instance

    // Aspect-oriented programming support
    public bool EnableAspectOriented { get; set; } = false;

    /// <summary>
    /// Use in-memory storage for feature flags (recommended for development/testing only)
    /// </summary>
    public FlaggyOptions UseInMemory()
    {
        DatabaseProvider = Enums.DatabaseProvider.InMemory;
        Provider = new InMemoryFeatureFlagProvider();
        UserProvider = new InMemoryUserProvider();
        return this;
    }

    /// <summary>
    /// Use PostgreSQL database for feature flags
    /// </summary>
    public FlaggyOptions UsePostgreSQL(string connectionString, string tableName = "feature_flags", string userTableName = "users", bool autoMigrate = true)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));

        DatabaseProvider = Enums.DatabaseProvider.PostgreSQL;
        ConnectionString = connectionString;
        TableName = tableName;
        UserTableName = userTableName;
        AutoMigrate = autoMigrate;
        return this;
    }

    /// <summary>
    /// Use MySQL database for feature flags
    /// </summary>
    public FlaggyOptions UseMySQL(string connectionString, string tableName = "feature_flags", string userTableName = "users", bool autoMigrate = true)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));

        DatabaseProvider = Enums.DatabaseProvider.MySQL;
        ConnectionString = connectionString;
        TableName = tableName;
        UserTableName = userTableName;
        AutoMigrate = autoMigrate;
        return this;
    }

    /// <summary>
    /// Use Microsoft SQL Server database for feature flags
    /// </summary>
    public FlaggyOptions UseMsSql(string connectionString, string tableName = "feature_flags", string userTableName = "users", bool autoMigrate = true)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));

        DatabaseProvider = Enums.DatabaseProvider.MsSql;
        ConnectionString = connectionString;
        TableName = tableName;
        UserTableName = userTableName;
        AutoMigrate = autoMigrate;
        return this;
    }

    /// <summary>
    /// Use Memory cache for feature flags
    /// </summary>
    public FlaggyOptions UseMemoryCache(TimeSpan? cacheExpiration = null)
    {
        CachingProvider = Enums.CachingProvider.Memory;
        CacheExpiration = cacheExpiration;
        return this;
    }

    /// <summary>
    /// Use Redis cache for feature flags
    /// </summary>
    public FlaggyOptions UseRedisCache(string redisConnectionString, TimeSpan? cacheExpiration = null, int redisDatabase = 0)
    {
        if (string.IsNullOrWhiteSpace(redisConnectionString))
            throw new ArgumentNullException(nameof(redisConnectionString));

        CachingProvider = Enums.CachingProvider.Redis;
        RedisConnectionString = redisConnectionString;
        RedisDatabase = redisDatabase;
        CacheExpiration = cacheExpiration;
        return this;
    }

    /// <summary>
    /// Use MongoDB database for feature flags
    /// </summary>
    public FlaggyOptions UseMongoDb(string connectionString, string databaseName, string collectionName = "feature_flags", string userCollectionName = "users", bool autoMigrate = true)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentNullException(nameof(databaseName));

        DatabaseProvider = Enums.DatabaseProvider.MongoDB;
        ConnectionString = connectionString;
        MongoDatabaseName = databaseName;
        CollectionName = collectionName;
        UserCollectionName = userCollectionName;
        AutoMigrate = autoMigrate;
        return this;
    }

    /// <summary>
    /// Use MongoDB database for feature flags with IMongoDatabase instance
    /// </summary>
    public FlaggyOptions UseMongoDb(object mongoDatabase, string collectionName = "feature_flags", string userCollectionName = "users", bool autoMigrate = true)
    {
        if (mongoDatabase == null)
            throw new ArgumentNullException(nameof(mongoDatabase));

        DatabaseProvider = Enums.DatabaseProvider.MongoDB;
        MongoDatabase = mongoDatabase;
        CollectionName = collectionName;
        UserCollectionName = userCollectionName;
        AutoMigrate = autoMigrate;
        return this;
    }
}
