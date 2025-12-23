using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;

namespace Flaggy.Provider.MongoDB.Migrations;

public interface IMongoDbMigration
{
    int Version { get; }
    string Description { get; }
    Task UpAsync(IMongoDatabase database, CancellationToken cancellationToken = default);
}

