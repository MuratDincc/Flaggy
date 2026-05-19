using System.Data;
using Dapper;
using Flaggy.Abstractions;
using Flaggy.Migrations;
using Flaggy.Models;
using Flaggy.Provider.MsSql.Migrations;
using Microsoft.Data.SqlClient;

namespace Flaggy.Provider.MsSql;

public class MsSqlUserProvider : IUserProvider
{
    private readonly string _connectionString;
    private readonly string _tableName;
    private readonly string _tableSchema;
    private readonly bool _autoMigrate;
    private readonly SemaphoreSlim _migrationLock = new(1, 1);
    private bool _migrationCompleted;

    public MsSqlUserProvider(string connectionString, string tableName = "users", string tableSchema = "dbo", bool autoMigrate = true)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _tableName = tableName;
        _tableSchema = tableSchema;
        _autoMigrate = autoMigrate;
    }

    private async Task EnsureMigrationAsync(CancellationToken cancellationToken = default)
    {
        if (!_autoMigrate || _migrationCompleted)
            return;

        await _migrationLock.WaitAsync(cancellationToken);
        try
        {
            if (_migrationCompleted)
                return;

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var migrator = new MsSqlDatabaseMigrator(connection, tableSchema: _tableSchema);
            migrator.AddMigration(new MsSqlMigration001_InitialCreate("feature_flags", _tableSchema));

            await migrator.MigrateAsync(cancellationToken);

            _migrationCompleted = true;
        }
        finally
        {
            _migrationLock.Release();
        }
    }

    public async Task<User?> GetUserAsync(string username, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        using var connection = new SqlConnection(_connectionString);
        var sql = $"SELECT username as Username, password_hash as PasswordHash, email as Email, created_at as CreatedAt, updated_at as UpdatedAt FROM [{_tableSchema}].[{_tableName}] WHERE username = @Username";
        return await connection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        using var connection = new SqlConnection(_connectionString);
        var sql = $"SELECT username as Username, password_hash as PasswordHash, email as Email, created_at as CreatedAt, updated_at as UpdatedAt FROM [{_tableSchema}].[{_tableName}]";
        return await connection.QueryAsync<User>(sql);
    }

    public async Task<bool> CreateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        await EnsureMigrationAsync(cancellationToken);

        try
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = $@"
                INSERT INTO [{_tableSchema}].[{_tableName}] (username, password_hash, email, created_at, updated_at)
                VALUES (@Username, @PasswordHash, @Email, @CreatedAt, @UpdatedAt)
            ";

            var rowsAffected = await connection.ExecuteAsync(sql, new
            {
                user.Username,
                user.PasswordHash,
                user.Email,
                CreatedAt = user.CreatedAt ?? DateTime.UtcNow,
                UpdatedAt = user.UpdatedAt ?? DateTime.UtcNow
            });

            return rowsAffected > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        await EnsureMigrationAsync(cancellationToken);

        try
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = $@"
                UPDATE [{_tableSchema}].[{_tableName}]
                SET password_hash = @PasswordHash,
                    email = @Email,
                    updated_at = @UpdatedAt
                WHERE username = @Username
            ";

            var rowsAffected = await connection.ExecuteAsync(sql, new
            {
                user.Username,
                user.PasswordHash,
                user.Email,
                UpdatedAt = DateTime.UtcNow
            });

            return rowsAffected > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteUserAsync(string username, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        try
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = $"DELETE FROM [{_tableSchema}].[{_tableName}] WHERE username = @Username";
            var rowsAffected = await connection.ExecuteAsync(sql, new { Username = username });
            return rowsAffected > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UserExistsAsync(string username, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        using var connection = new SqlConnection(_connectionString);
        var sql = $"SELECT COUNT(1) FROM [{_tableSchema}].[{_tableName}] WHERE username = @Username";
        var count = await connection.ExecuteScalarAsync<int>(sql, new { Username = username });
        return count > 0;
    }
}