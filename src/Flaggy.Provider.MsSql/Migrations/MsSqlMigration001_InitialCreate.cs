using System.Data;
using Dapper;
using Flaggy.Migrations;
using Flaggy.Services;

namespace Flaggy.Provider.MsSql.Migrations;

public class MsSqlMigration001_InitialCreate : IMigration
{
    private readonly string _tableName;
    private readonly string _tableSchema;

    public MsSqlMigration001_InitialCreate(string tableName = "feature_flags", string tableSchema = "dbo")
    {
        _tableName = tableName;
        _tableSchema = tableSchema;
    }

    public int Version => 1;
    public string Description => "Initial database setup - create feature_flags and users tables";

    public async Task UpAsync(IDbConnection connection, CancellationToken cancellationToken = default)
    {
        // Create feature_flags table
        var createFlagsTableSql = $@"IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{_tableSchema}].[{_tableName}]') AND type in (N'U'))
        BEGIN
            CREATE TABLE [{_tableSchema}].[{_tableName}] (
                [key] NVARCHAR(255) PRIMARY KEY,
                is_enabled BIT NOT NULL DEFAULT 0,
                [value] NVARCHAR(MAX) NULL,
                description NVARCHAR(MAX) NULL,
                created_at DATETIME2 NULL,
                updated_at DATETIME2 NULL
            )
        END";
        await connection.ExecuteAsync(createFlagsTableSql);

        // Create users table
        using var command = connection.CreateCommand();
        command.CommandText = @"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[users]') AND type in (N'U'))
            BEGIN
                CREATE TABLE [users] (
                    username NVARCHAR(255) PRIMARY KEY,
                    password_hash NVARCHAR(500) NOT NULL,
                    email NVARCHAR(255) NULL,
                    created_at DATETIME2 NULL,
                    updated_at DATETIME2 NULL
                )
            END;

            -- Insert default admin user only if users table is empty
            IF NOT EXISTS (SELECT 1 FROM [users])
            BEGIN
                INSERT INTO [users] (username, password_hash, email, created_at, updated_at)
                VALUES ('admin', @PasswordHash, NULL, GETUTCDATE(), GETUTCDATE())
            END
        ";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@PasswordHash";
        parameter.Value = PasswordHasher.HashPassword("admin");
        command.Parameters.Add(parameter);

        await Task.Run(() => command.ExecuteNonQuery(), cancellationToken);
    }
}