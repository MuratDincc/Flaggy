using System.Data;
using Dapper;
using Flaggy.Migrations;

namespace Flaggy.Provider.MySQL.Migrations;

public class MySqlDatabaseMigrator : DatabaseMigrator
{
    public MySqlDatabaseMigrator(IDbConnection connection, string versionTableName = "flaggy_migrations")
        : base(connection, versionTableName)
    {
    }

    protected override async Task EnsureVersionTableExistsAsync(CancellationToken cancellationToken = default)
    {
        var sql = $@"CREATE TABLE IF NOT EXISTS {VersionTableName} (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Version INT NOT NULL,
            Description VARCHAR(500) NOT NULL,
            AppliedAt DATETIME NOT NULL,
            UNIQUE KEY UK_Version (Version)
        )";
        await Connection.ExecuteAsync(sql);
    }

    protected override async Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sql = $"SELECT MAX(Version) FROM {VersionTableName}";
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
        var sql = $"INSERT INTO {VersionTableName} (Version, Description, AppliedAt) VALUES (@Version, @Description, @AppliedAt)";
        await Connection.ExecuteAsync(sql, new
        {
            Version = version,
            Description = description,
            AppliedAt = DateTime.UtcNow
        });
    }
}
