using Microsoft.AspNetCore.Builder;

namespace Flaggy.UI.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseFlaggyUI(this IApplicationBuilder app)
    {
        return app.UseFlaggyUI(new FlaggyUIOptions());
    }

    public static IApplicationBuilder UseFlaggyUI(this IApplicationBuilder app, Action<FlaggyUIOptions> configure)
    {
        var options = new FlaggyUIOptions();
        configure(options);
        return app.UseFlaggyUI(options);
    }

    public static IApplicationBuilder UseFlaggyUI(this IApplicationBuilder app, FlaggyUIOptions options)
    {
        app.UseMiddleware<FlaggyUIMiddleware>(options);
        return app;
    }
}
