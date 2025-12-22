namespace Flaggy.Enums;

/// <summary>
/// Specifies the database provider to use for feature flags
/// </summary>
public enum DatabaseProvider
{
    /// <summary>
    /// Use in-memory storage (for development/testing)
    /// </summary>
    InMemory = 0,

    /// <summary>
    /// Use PostgreSQL database
    /// </summary>
    PostgreSQL = 1,

    /// <summary>
    /// Use MySQL database
    /// </summary>
    MySQL = 2,

    /// <summary>
    /// Use Microsoft SQL Server database
    /// </summary>
    MsSql = 3,

    /// <summary>
    /// Use MongoDB database
    /// </summary>
    MongoDB = 4
}
