using Microsoft.Extensions.Hosting;
namespace ProjectManagementMod;

[DisplayName("Project Management")]
[Description("Project portfolio, iteration, workflow and work item management module")]
public static class ModuleExtensions
{
    /// <summary>
    /// module services or init task
    /// </summary>
    public static IHostApplicationBuilder AddProjectManagementMod(this IHostApplicationBuilder builder)
    {
        builder.AddModServices();
        return builder;
    }

    // The module services registration
    private static IHostApplicationBuilder AddModServices(this IHostApplicationBuilder builder)
    {
        // custom services registration
        return builder;
    }

    // The module middlewares registration
    public static WebApplication UseProjectManagementModServices(this WebApplication app)
    {
       // custom middlewares and init task
       return app;
    }
}