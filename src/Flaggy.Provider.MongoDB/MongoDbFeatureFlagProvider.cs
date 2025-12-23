using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flaggy.Abstractions;
using Flaggy.Models;
using Flaggy.Provider.MongoDB.Migrations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Flaggy.Provider.MongoDB;

public class MongoDbFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly IMongoDatabase _database;
    private readonly string _collectionName;
    private readonly bool _autoMigrate;
    private bool _migrationCompleted;
    private readonly SemaphoreSlim _migrationLock = new(1, 1);

    public MongoDbFeatureFlagProvider(string connectionString, string databaseName, string collectionName = "feature_flags", bool autoMigrate = true)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentNullException(nameof(databaseName));

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
        _collectionName = collectionName;
        _autoMigrate = autoMigrate;
    }

    public MongoDbFeatureFlagProvider(IMongoDatabase database, string collectionName = "feature_flags", bool autoMigrate = true)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _collectionName = collectionName;
        _autoMigrate = autoMigrate;
    }

    private IMongoCollection<FeatureFlagDocument> GetCollection()
    {
        return _database.GetCollection<FeatureFlagDocument>(_collectionName);
    }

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

            var migrator = new MongoDbDatabaseMigrator(_database);
            migrator.AddMigration(new MongoDbMigration001_InitialCreate(_collectionName));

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
        var collection = GetCollection();
        var filter = Builders<FeatureFlagDocument>.Filter.Eq(x => x.Key, key);
        var document = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        return document?.ToFeatureFlag();
    }

    public async Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        var collection = GetCollection();
        var documents = await collection.Find(_ => true).ToListAsync(cancellationToken);
        return documents.Select(d => d.ToFeatureFlag());
    }

    public async Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        if (flag == null || string.IsNullOrWhiteSpace(flag.Key))
        {
            return false;
        }

        await EnsureMigrationAsync(cancellationToken);
        var collection = GetCollection();

        flag.CreatedAt = DateTime.UtcNow;
        flag.UpdatedAt = DateTime.UtcNow;

        var document = FeatureFlagDocument.FromFeatureFlag(flag);

        // Ensure Key is not null or empty
        if (string.IsNullOrWhiteSpace(document.Key))
        {
            return false;
        }

        try
        {
            await collection.InsertOneAsync(document, cancellationToken: cancellationToken);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            // Flag already exists
            return false;
        }
        catch (Exception)
        {
            // Other exceptions - return false instead of throwing
            return false;
        }
    }

    public async Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        if (flag == null || string.IsNullOrWhiteSpace(flag.Key))
        {
            return false;
        }

        await EnsureMigrationAsync(cancellationToken);
        var collection = GetCollection();

        flag.UpdatedAt = DateTime.UtcNow;

        var filter = Builders<FeatureFlagDocument>.Filter.Eq(x => x.Key, flag.Key);
        var document = FeatureFlagDocument.FromFeatureFlag(flag);

        // Ensure Key is not null or empty
        if (string.IsNullOrWhiteSpace(document.Key))
        {
            return false;
        }

        var result = await collection.ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);
        return result.ModifiedCount > 0;
    }

    public async Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);
        var collection = GetCollection();
        var filter = Builders<FeatureFlagDocument>.Filter.Eq(x => x.Key, key);
        var result = await collection.DeleteOneAsync(filter, cancellationToken);
        return result.DeletedCount > 0;
    }
}

internal class FeatureFlagDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRequired]
    [BsonElement("key")]
    public string Key { get; set; } = string.Empty;

    [BsonElement("is_enabled")]
    public bool IsEnabled { get; set; }

    [BsonElement("value")]
    public string? Value { get; set; }

    [BsonElement("description")]
    public string? Description { get; set; }

    [BsonElement("created_at")]
    public DateTime? CreatedAt { get; set; }

    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    public FeatureFlag ToFeatureFlag()
    {
        return new FeatureFlag
        {
            Key = Key,
            IsEnabled = IsEnabled,
            Value = Value,
            Description = Description,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };
    }

    public static FeatureFlagDocument FromFeatureFlag(FeatureFlag flag)
    {
        if (flag == null)
            throw new ArgumentNullException(nameof(flag));

        if (string.IsNullOrWhiteSpace(flag.Key))
            throw new ArgumentException("Flag key cannot be null or empty", nameof(flag));

        return new FeatureFlagDocument
        {
            Key = flag.Key,
            IsEnabled = flag.IsEnabled,
            Value = flag.Value,
            Description = flag.Description,
            CreatedAt = flag.CreatedAt,
            UpdatedAt = flag.UpdatedAt
        };
    }
}

