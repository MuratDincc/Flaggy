using System.Data;

namespace Flaggy.Migrations;

public interface IMigration
{
    int Version { get; }
    string Description { get; }
    Task UpAsync(IDbConnection connection, CancellationToken cancellationToken = default);
}
