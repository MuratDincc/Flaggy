using Microsoft.AspNetCore.Http;

namespace Flaggy.UI;

public class FlaggyUIOptions
{
    public string RoutePrefix { get; set; } = "/flaggy";
    public bool RequireAuthorization { get; set; } = false;
    public Func<HttpContext, bool>? AuthorizationFilter { get; set; }

    /// <summary>
    /// Username for dashboard authentication. Default is "admin"
    /// </summary>
    [Obsolete("Username-based authentication via options is deprecated. Users are now managed through IUserProvider. This property is kept for backwards compatibility and will be used as a fallback if no users exist in the database.")]
    public string Username { get; set; } = "admin";

    /// <summary>
    /// Password for dashboard authentication. Default is "admin"
    /// </summary>
    [Obsolete("Password-based authentication via options is deprecated. Users are now managed through IUserProvider. This property is kept for backwards compatibility and will be used as a fallback if no users exist in the database.")]
    public string Password { get; set; } = "admin";

    /// <summary>
    /// Enable simple username/password authentication for the dashboard. Default is true.
    /// </summary>
    public bool EnableAuthentication { get; set; } = true;
}
