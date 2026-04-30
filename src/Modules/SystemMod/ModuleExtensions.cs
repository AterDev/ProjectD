using Microsoft.Extensions.Hosting;
namespace SystemMod;

[DisplayName("ProjectD::System Management")]
[Description("System user, role, authentication and storage support.")]
public static class ModuleExtensions
{
    /// <summary>
    /// module services or init task
    /// </summary>
    public static IHostApplicationBuilder AddSystemMod(this IHostApplicationBuilder builder)
    {
        builder.AddModServices();
        return builder;
    }

    // The module services registration
    private static IHostApplicationBuilder AddModServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHostedService<SystemMod.Services.InitSystemModService>();
        return builder;
    }

    // The module middlewares registration
    public static WebApplication UseSystemModServices(this WebApplication app)
    {
       // custom middlewares and init task
       return app;
    }
}