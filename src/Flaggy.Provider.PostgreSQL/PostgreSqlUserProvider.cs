using System.Data;
using Dapper;
using Flaggy.Abstractions;
using Flaggy.Migrations;
using Flaggy.Models;
using Flaggy.Provider.PostgreSQL.Migrations;
using Npgsql;

namespace Flaggy.Provider.PostgreSQL;

public class PostgreSqlUserProvider : IUserProvider
{
    private readonly string _connectionString;
    private readonly string _tableName;
    private readonly bool _autoMigrate;
    private readonly SemaphoreSlim _migrationLock = new(1, 1);
    private bool _migrationCompleted;

    public PostgreSqlUserProvider(string connectionString, string tableName = "users", bool autoMigrate = true)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _tableName = tableName;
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

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var migrator = new PostgreSqlDatabaseMigrator(connection);
            migrator.AddMigration(new PostgreSqlMigration001_InitialCreate("feature_flags"));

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

        using var connection = new NpgsqlConnection(_connectionString);
        var sql = $"SELECT username AS Username, password_hash AS PasswordHash, email AS Email, created_at AS CreatedAt, updated_at AS UpdatedAt FROM {_tableName} WHERE username = @Username";
        return await connection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        using var connection = new NpgsqlConnection(_connectionString);
        var sql = $"SELECT username AS Username, password_hash AS PasswordHash, email AS Email, created_at AS CreatedAt, updated_at AS UpdatedAt FROM {_tableName}";
        return await connection.QueryAsync<User>(sql);
    }

    public async Task<bool> CreateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        await EnsureMigrationAsync(cancellationToken);

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            var sql = $@"
                INSERT INTO {_tableName} (username, password_hash, email, created_at, updated_at)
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
            using var connection = new NpgsqlConnection(_connectionString);
            var sql = $@"
                UPDATE {_tableName}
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
            using var connection = new NpgsqlConnection(_connectionString);
            var sql = $"DELETE FROM {_tableName} WHERE username = @Username";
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

        using var connection = new NpgsqlConnection(_connectionString);
        var sql = $"SELECT COUNT(1) FROM {_tableName} WHERE username = @Username";
        var count = await connection.ExecuteScalarAsync<int>(sql, new { Username = username });
        return count > 0;
    }
}
