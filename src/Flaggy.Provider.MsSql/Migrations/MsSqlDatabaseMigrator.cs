using System.Data;
using Dapper;
using Flaggy.Migrations;

namespace Flaggy.Provider.MsSql.Migrations;

public class MsSqlDatabaseMigrator : DatabaseMigrator
{
    private readonly string _tableSchema;

    public MsSqlDatabaseMigrator(IDbConnection connection, string versionTableName = "flaggy_migrations", string tableSchema = "dbo")
        : base(connection, versionTableName)
    {
        _tableSchema = tableSchema;
    }

    protected override async Task EnsureVersionTableExistsAsync(CancellationToken cancellationToken = default)
    {
        var sql = $@"IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{_tableSchema}].[{VersionTableName}]') AND type in (N'U'))
        BEGIN
            CREATE TABLE [{_tableSchema}].[{VersionTableName}] (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                Version INT NOT NULL UNIQUE,
                Description NVARCHAR(500) NOT NULL,
                AppliedAt DATETIME NOT NULL
            )
        END";
        await Connection.ExecuteAsync(sql);
    }

    protected override async Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sql = $"SELECT MAX(Version) FROM [{_tableSchema}].[{VersionTableName}]";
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
        var sql = $"INSERT INTO [{_tableSchema}].[{VersionTableName}] (Version, Description, AppliedAt) VALUES (@Version, @Description, @AppliedAt)";
        await Connection.ExecuteAsync(sql, new
        {
            Version = version,
            Description = description,
            AppliedAt = DateTime.UtcNow
        });
    }
}