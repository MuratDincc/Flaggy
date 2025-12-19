using System.Data;
using Dapper;
using Flaggy.Migrations;

namespace Flaggy.Provider.PostgreSQL.Migrations;

public class PostgreSqlDatabaseMigrator : DatabaseMigrator
{
    public PostgreSqlDatabaseMigrator(IDbConnection connection, string versionTableName = "flaggy_migrations")
        : base(connection, versionTableName)
    {
    }

    protected override async Task EnsureVersionTableExistsAsync(CancellationToken cancellationToken = default)
    {
        var sql = $@"CREATE TABLE IF NOT EXISTS {VersionTableName} (
            id SERIAL PRIMARY KEY,
            version INT NOT NULL UNIQUE,
            description VARCHAR(500) NOT NULL,
            applied_at TIMESTAMP NOT NULL
        )";
        await Connection.ExecuteAsync(sql);
    }

    protected override async Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sql = $"SELECT MAX(version) FROM {VersionTableName}";
            var version = await Connection.QueryFirstOrDefaultAsync<int?>(sql);
            return version ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    protected override async Task UpdateVersionAsync(int version, string description, CancellationToken cancellationToken = default)
    {
        var sql = $"INSERT INTO {VersionTableName} (version, description, applied_at) VALUES (@Version, @Description, @AppliedAt)";
        await Connection.ExecuteAsync(sql, new
        {
            Version = version,
            Description = description,
            AppliedAt = DateTime.UtcNow
        });
    }
}
