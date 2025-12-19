using System.Data;

namespace Flaggy.Migrations;

public abstract class DatabaseMigrator
{
    private readonly IDbConnection _connection;
    private readonly string _versionTableName;
    private readonly List<IMigration> _migrations;

    public DatabaseMigrator(IDbConnection connection, string versionTableName = "flaggy_migrations")
    {
        _connection = connection;
        _versionTableName = versionTableName;
        _migrations = new List<IMigration>();
    }

    public void AddMigration(IMigration migration)
    {
        _migrations.Add(migration);
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        await EnsureVersionTableExistsAsync(cancellationToken);

        var currentVersion = await GetCurrentVersionAsync(cancellationToken);

        var pendingMigrations = _migrations
            .Where(m => m.Version > currentVersion)
            .OrderBy(m => m.Version)
            .ToList();

        foreach (var migration in pendingMigrations)
        {
            await migration.UpAsync(_connection, cancellationToken);
            await UpdateVersionAsync(migration.Version, migration.Description, cancellationToken);
        }
    }

    protected abstract Task EnsureVersionTableExistsAsync(CancellationToken cancellationToken = default);
    protected abstract Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default);
    protected abstract Task UpdateVersionAsync(int version, string description, CancellationToken cancellationToken = default);

    protected IDbConnection Connection => _connection;
    protected string VersionTableName => _versionTableName;
}
