using System.Data;
using Dapper;
using Flaggy.Abstractions;
using Flaggy.Models;
using Flaggy.Provider.MsSql.Migrations;
using Microsoft.Data.SqlClient;

namespace Flaggy.Provider.MsSql;

public class MsSqlFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly string _connectionString;
    private readonly string _tableName;
    private readonly string _tableSchema;
    private readonly bool _autoMigrate;
    private bool _migrationCompleted;
    private readonly SemaphoreSlim _migrationLock = new(1, 1);

    public MsSqlFeatureFlagProvider(string connectionString, string tableName = "feature_flags", string tableSchema = "dbo", bool autoMigrate = true)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _tableName = tableName;
        _tableSchema = tableSchema;
        _autoMigrate = autoMigrate;
    }

    private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    private async Task EnsureMigrationAsync(CancellationToken cancellationToken = default)
    {
        if (!_autoMigrate || _migrationCompleted)
        {
            return;
        }

        await _migrationLock.WaitAsync(cancellationToken);
        try
        {
            if (_migrationCompleted)
            {
                return;
            }

            using var connection = CreateConnection();
            connection.Open();

            var migrator = new MsSqlDatabaseMigrator(connection);
            migrator.AddMigration(new MsSqlMigration001_InitialCreate(_tableName));

            await migrator.MigrateAsync(cancellationToken);
            _migrationCompleted = true;
        }
        finally
        {
            _migrationLock.Release();
        }
    }

    public async Task<FeatureFlag?> GetFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        using var connection = CreateConnection();
        var sql = $"SELECT [key] as Key, is_enabled as IsEnabled, [value] as Value, description as Description, created_at as CreatedAt, updated_at as UpdatedAt FROM [{_tableSchema}].[{_tableName}] WHERE [key] = @Key";
        return await connection.QueryFirstOrDefaultAsync<FeatureFlag>(sql, new { Key = key });
    }

    public async Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        using var connection = CreateConnection();
        var sql = $"SELECT [key] as Key, is_enabled as IsEnabled, [value] as Value, description as Description, created_at as CreatedAt, updated_at as UpdatedAt FROM [{_tableSchema}].[{_tableName}]";
        return await connection.QueryAsync<FeatureFlag>(sql);
    }

    public async Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        using var connection = CreateConnection();
        var sql = $@"INSERT INTO [{_tableSchema}].[{_tableName}] ([key], is_enabled, [value], description, created_at, updated_at)
                     VALUES (@Key, @IsEnabled, @Value, @Description, @CreatedAt, @UpdatedAt)";

        flag.CreatedAt = DateTime.UtcNow;
        flag.UpdatedAt = DateTime.UtcNow;

        var rowsAffected = await connection.ExecuteAsync(sql, flag);
        return rowsAffected > 0;
    }

    public async Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        using var connection = CreateConnection();
        var sql = $@"UPDATE [{_tableSchema}].[{_tableName}]
                     SET is_enabled = @IsEnabled, [value] = @Value, description = @Description, updated_at = @UpdatedAt
                     WHERE [key] = @Key";

        flag.UpdatedAt = DateTime.UtcNow;

        var rowsAffected = await connection.ExecuteAsync(sql, flag);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        using var connection = CreateConnection();
        var sql = $"DELETE FROM [{_tableSchema}].[{_tableName}] WHERE [key] = @Key";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Key = key });
        return rowsAffected > 0;
    }
}