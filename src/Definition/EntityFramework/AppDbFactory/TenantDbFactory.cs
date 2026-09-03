using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EntityFramework.AppDbFactory;

/// <summary>
/// Compatibility alias for modules created before <see cref="AppDbFactory"/> was introduced.
/// </summary>
/// <param name="configuration"></param>
public class TenantDbFactory(
    IOptions<ComponentOption> options,
    IConfiguration configuration,
    IServiceScopeFactory tenantScopeFactory
)
    : AppDbFactory(options, configuration, tenantScopeFactory);
