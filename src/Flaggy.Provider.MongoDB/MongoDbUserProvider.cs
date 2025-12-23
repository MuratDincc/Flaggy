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

public class MongoDbUserProvider : IUserProvider
{
    private readonly IMongoDatabase _database;
    private readonly string _collectionName;
    private readonly bool _autoMigrate;
    private readonly SemaphoreSlim _migrationLock = new(1, 1);
    private bool _migrationCompleted;

    public MongoDbUserProvider(string connectionString, string databaseName, string collectionName = "users", bool autoMigrate = true)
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

    public MongoDbUserProvider(IMongoDatabase database, string collectionName = "users", bool autoMigrate = true)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _collectionName = collectionName;
        _autoMigrate = autoMigrate;
    }

    private IMongoCollection<UserDocument> GetCollection()
    {
        return _database.GetCollection<UserDocument>(_collectionName);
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

            var migrator = new MongoDbDatabaseMigrator(_database);
            migrator.AddMigration(new MongoDbMigration001_InitialCreate("feature_flags", _collectionName));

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

        var collection = GetCollection();
        var filter = Builders<UserDocument>.Filter.Eq(x => x.Username, username);
        var document = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        return document?.ToUser();
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        var collection = GetCollection();
        var documents = await collection.Find(_ => true).ToListAsync(cancellationToken);
        return documents.Select(d => d.ToUser());
    }

    public async Task<bool> CreateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        await EnsureMigrationAsync(cancellationToken);

        try
        {
            var collection = GetCollection();
            var document = UserDocument.FromUser(user);

            if (document.CreatedAt == null)
                document.CreatedAt = DateTime.UtcNow;
            if (document.UpdatedAt == null)
                document.UpdatedAt = DateTime.UtcNow;

            await collection.InsertOneAsync(document, cancellationToken: cancellationToken);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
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
            var collection = GetCollection();
            var filter = Builders<UserDocument>.Filter.Eq(x => x.Username, user.Username);
            var document = UserDocument.FromUser(user);
            document.UpdatedAt = DateTime.UtcNow;

            var result = await collection.ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);
            return result.ModifiedCount > 0;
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
            var collection = GetCollection();
            var filter = Builders<UserDocument>.Filter.Eq(x => x.Username, username);
            var result = await collection.DeleteOneAsync(filter, cancellationToken);
            return result.DeletedCount > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UserExistsAsync(string username, CancellationToken cancellationToken = default)
    {
        await EnsureMigrationAsync(cancellationToken);

        var collection = GetCollection();
        var filter = Builders<UserDocument>.Filter.Eq(x => x.Username, username);
        var count = await collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        return count > 0;
    }
}

internal class UserDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRequired]
    [BsonElement("username")]
    public string Username { get; set; } = string.Empty;

    [BsonRequired]
    [BsonElement("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("email")]
    public string? Email { get; set; }

    [BsonElement("created_at")]
    public DateTime? CreatedAt { get; set; }

    [BsonElement("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    public User ToUser()
    {
        return new User
        {
            Username = Username,
            PasswordHash = PasswordHash,
            Email = Email,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };
    }

    public static UserDocument FromUser(User user)
    {
        return new UserDocument
        {
            Username = user.Username,
            PasswordHash = user.PasswordHash,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}

