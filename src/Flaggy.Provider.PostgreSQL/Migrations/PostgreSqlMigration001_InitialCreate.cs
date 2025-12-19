using System.Data;
using Dapper;
using Flaggy.Migrations;
using Flaggy.Services;

namespace Flaggy.Provider.PostgreSQL.Migrations;

public class PostgreSqlMigration001_InitialCreate : IMigration
{
    private readonly string _tableName;

    public PostgreSqlMigration001_InitialCreate(string tableName = "feature_flags")
    {
        _tableName = tableName;
    }

    public int Version => 1;
    public string Description => "Initial database setup - create feature_flags and users tables";

    public async Task UpAsync(IDbConnection connection, CancellationToken cancellationToken = default)
    {
        // Create feature_flags table
        var createFlagsTableSql = $@"CREATE TABLE IF NOT EXISTS {_tableName} (
            key VARCHAR(255) PRIMARY KEY,
            is_enabled BOOLEAN NOT NULL DEFAULT FALSE,
            value TEXT NULL,
            description TEXT NULL,
            created_at TIMESTAMP NULL,
            updated_at TIMESTAMP NULL
        )";
        await connection.ExecuteAsync(createFlagsTableSql);

        // Create users table
        using var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS users (
                username VARCHAR(255) PRIMARY KEY,
                password_hash VARCHAR(500) NOT NULL,
                email VARCHAR(255) NULL,
                created_at TIMESTAMP NULL,
                updated_at TIMESTAMP NULL
            );

            -- Insert default admin user only if users table is empty
            INSERT INTO users (username, password_hash, email, created_at, updated_at)
            SELECT 'admin', @PasswordHash, NULL, NOW(), NOW()
            WHERE NOT EXISTS (SELECT 1 FROM users);
        ";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@PasswordHash";
        parameter.Value = PasswordHasher.HashPassword("admin");
        command.Parameters.Add(parameter);

        await Task.Run(() => command.ExecuteNonQuery(), cancellationToken);
    }
}
