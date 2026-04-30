using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ProjectManagementMod.Services;

/// <summary>
/// module init host service
/// </summary>
public class InitProjectManagementModService(
    ILogger<InitProjectManagementModService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // using var scope = serviceProvider.CreateScope();

        try
        {
            logger.LogInformation("ProjectManagementMod initializing...");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ProjectManagementMod initialization failed");
            return;
        }
        finally
        {
        }
    }
}