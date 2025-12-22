using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flaggy.Migrations;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Flaggy.Provider.MongoDB.Migrations;

public class MongoDbDatabaseMigrator
{
    private readonly IMongoDatabase _database;
    private readonly string _versionCollectionName;
    private readonly List<IMongoDbMigration> _migrations;

    public MongoDbDatabaseMigrator(IMongoDatabase database, string? versionCollectionName = null)
    {
        _database = database;
        _versionCollectionName = versionCollectionName ?? "flaggy_migrations";
        _migrations = new List<IMongoDbMigration>();
    }

    public void AddMigration(IMongoDbMigration migration)
    {
        _migrations.Add(migration);
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        await EnsureVersionCollectionExistsAsync(cancellationToken);

        var currentVersion = await GetCurrentVersionAsync(cancellationToken);

        var pendingMigrations = _migrations
            .Where(m => m.Version > currentVersion)
            .OrderBy(m => m.Version)
            .ToList();

        foreach (var migration in pendingMigrations)
        {
            await migration.UpAsync(_database, cancellationToken);
            await UpdateVersionAsync(migration.Version, migration.Description, cancellationToken);
        }
    }

    private async Task EnsureVersionCollectionExistsAsync(CancellationToken cancellationToken = default)
    {
        var collection = _database.GetCollection<MigrationDocument>(_versionCollectionName);

        var indexOptions = new CreateIndexOptions { Unique = true };
        var indexDefinition = Builders<MigrationDocument>.IndexKeys.Ascending(x => x.Version);
        var indexModel = new CreateIndexModel<MigrationDocument>(indexDefinition, indexOptions);

        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private async Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var collection = _database.GetCollection<MigrationDocument>(_versionCollectionName);
            var sort = Builders<MigrationDocument>.Sort.Descending(x => x.Version);
            var latest = await collection.Find(_ => true).Sort(sort).Limit(1).FirstOrDefaultAsync(cancellationToken);
            return latest?.Version ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    private async Task UpdateVersionAsync(int version, string description, CancellationToken cancellationToken = default)
    {
        var collection = _database.GetCollection<MigrationDocument>(_versionCollectionName);
        var document = new MigrationDocument
        {
            Version = version,
            Description = description,
            AppliedAt = DateTime.UtcNow
        };
        await collection.InsertOneAsync(document, cancellationToken: cancellationToken);
    }

    private class MigrationDocument
    {
        public ObjectId Id { get; set; }
        public int Version { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime AppliedAt { get; set; }
    }
}

