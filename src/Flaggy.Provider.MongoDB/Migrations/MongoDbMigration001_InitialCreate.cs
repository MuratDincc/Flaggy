using System;
using System.Threading;
using System.Threading.Tasks;
using Flaggy.Provider.MongoDB.Migrations;
using Flaggy.Services;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Flaggy.Provider.MongoDB.Migrations;

public class MongoDbMigration001_InitialCreate : IMongoDbMigration
{
    private readonly string _featureFlagsCollectionName;
    private readonly string _usersCollectionName;

    public MongoDbMigration001_InitialCreate(string? featureFlagsCollectionName = null, string? usersCollectionName = null)
    {
        _featureFlagsCollectionName = featureFlagsCollectionName ?? "feature_flags";
        _usersCollectionName = usersCollectionName ?? "users";
    }

    public int Version => 1;
    public string Description => "Initial database setup - create feature_flags and users collections";

    public async Task UpAsync(IMongoDatabase database, CancellationToken cancellationToken = default)
    {
        // Create feature_flags collection
        try
        {
            await database.CreateCollectionAsync(_featureFlagsCollectionName, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "NamespaceExists")
        {
            // Collection already exists, continue
        }

        var featureFlagsCollection = database.GetCollection<BsonDocument>(_featureFlagsCollectionName);

        // Create unique index on key field
        try
        {
            var keyIndexOptions = new CreateIndexOptions { Unique = true };
            var keyIndexDefinition = Builders<BsonDocument>.IndexKeys.Ascending("key");
            var keyIndexModel = new CreateIndexModel<BsonDocument>(keyIndexDefinition, keyIndexOptions);
            await featureFlagsCollection.Indexes.CreateOneAsync(keyIndexModel, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "IndexOptionsConflict" || ex.CodeName == "IndexKeySpecsConflict")
        {
            // Index already exists, continue
        }

        // Create users collection
        try
        {
            await database.CreateCollectionAsync(_usersCollectionName, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "NamespaceExists")
        {
            // Collection already exists, continue
        }

        var usersCollection = database.GetCollection<BsonDocument>(_usersCollectionName);

        // Create unique index on username field
        try
        {
            var usernameIndexOptions = new CreateIndexOptions { Unique = true };
            var usernameIndexDefinition = Builders<BsonDocument>.IndexKeys.Ascending("username");
            var usernameIndexModel = new CreateIndexModel<BsonDocument>(usernameIndexDefinition, usernameIndexOptions);
            await usersCollection.Indexes.CreateOneAsync(usernameIndexModel, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.CodeName == "IndexOptionsConflict" || ex.CodeName == "IndexKeySpecsConflict")
        {
            // Index already exists, continue
        }

        // Insert default admin user only if users collection is empty
        var userCount = await usersCollection.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty, cancellationToken: cancellationToken);
        if (userCount == 0)
        {
            try
            {
                var adminUser = new BsonDocument
                {
                    { "username", "admin" },
                    { "password_hash", PasswordHasher.HashPassword("admin") },
                    { "email", BsonNull.Value },
                    { "created_at", DateTime.UtcNow },
                    { "updated_at", DateTime.UtcNow }
                };
                await usersCollection.InsertOneAsync(adminUser, cancellationToken: cancellationToken);
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                // Admin user already exists, ignore
            }
        }
    }
}

