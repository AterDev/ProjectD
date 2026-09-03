using Entity;
using Entity.SystemMod;
using Microsoft.EntityFrameworkCore;
using Perigon.AspNetCore.Constants;
using Perigon.AspNetCore.Utils;
using System.Diagnostics;

namespace MigrationService;

public class Worker(
    IServiceProvider serviceProvider,
    IHostApplicationLifetime hostApplicationLifetime,
    ILogger<Worker> logger
) : BackgroundService
{
    private readonly ILogger<Worker> _logger = logger;
    public const string ActivitySourceName = "Migrations";
    private static readonly ActivitySource _activitySource = new(ActivitySourceName);

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        using var activity = _activitySource.StartActivity(
            "Migrating database",
            ActivityKind.Client
        );
        try
        {
            using var scope = serviceProvider.CreateScope();
            _logger.LogInformation("migrations {db}", nameof(DefaultDbContext));
            var dbContext = scope.ServiceProvider.GetRequiredService<DefaultDbContext>();
            await RunMigrationAsync(dbContext, cancellationToken);
            await InitAsync(dbContext, cancellationToken);
        }
        catch (Exception ex)
        {
            activity?.AddException(ex);
            _logger.LogError(ex, "Database migration or initialization failed.");
        }
        finally
        {
            hostApplicationLifetime.StopApplication();
        }
    }

    private static async Task RunMigrationAsync<T>(T dbContext, CancellationToken cancellationToken)
        where T : DbContext
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        });
    }

    private static async Task InitAsync(DefaultDbContext dbContext, CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            var domain = "default.com";
            var tenant = await dbContext.Tenants.FirstOrDefaultAsync(x => x.Domain == domain, cancellationToken);
            if (tenant is null)
            {
                tenant = new Tenant()
                {
                    Domain = domain,
                    Name = AppConst.Default,
                    Description = "This is default tenant, created by system.",
                };
                dbContext.Add(tenant);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            dbContext.SetTenantId(tenant.Id);

            var roles = await dbContext.SystemRoles
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == tenant.Id)
                .ToListAsync(cancellationToken);

            var requiredRoles = new Dictionary<string, string>
            {
                [WebConst.SuperAdmin] = "超级管理员",
                [WebConst.AdminUser] = "管理员",
                [WebConst.User] = "普通用户",
            };

            foreach (var (roleName, displayName) in requiredRoles)
            {
                if (roles.All(x => x.Name != roleName))
                {
                    dbContext.SystemRoles.Add(new SystemRole
                    {
                        TenantId = tenant.Id,
                        Name = roleName,
                        DisplayName = displayName,
                        Description = $"Seeded system role: {roleName}",
                        IsSystem = true,
                    });
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            var adminEmail = "admin@default.com";
            var admin = await dbContext.SystemUsers
                .IgnoreQueryFilters()
                .Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.TenantId == tenant.Id && x.Email == adminEmail, cancellationToken);
            if (admin is null)
            {
                var salt = HashCrypto.BuildSalt();
                admin = new SystemUser
                {
                    TenantId = tenant.Id,
                    UserName = "admin",
                    Email = adminEmail,
                    RealName = "Default Admin",
                    PasswordSalt = salt,
                    PasswordHash = HashCrypto.GeneratePwd("Perigon.2026", salt),
                };
                dbContext.SystemUsers.Add(admin);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var seededRoles = await dbContext.SystemRoles
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == tenant.Id && (x.Name == WebConst.SuperAdmin || x.Name == WebConst.AdminUser || x.Name == WebConst.User))
                .ToListAsync(cancellationToken);

            var existedRoleIds = await dbContext.SystemUserRoles
                .IgnoreQueryFilters()
                .Where(x => x.SystemUserId == admin.Id)
                .Select(x => x.SystemRoleId)
                .ToListAsync(cancellationToken);

            foreach (var role in seededRoles.Where(x => !existedRoleIds.Contains(x.Id)))
            {
                dbContext.SystemUserRoles.Add(new SystemUserRole
                {
                    TenantId = tenant.Id,
                    SystemUserId = admin.Id,
                    SystemRoleId = role.Id,
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        });
    }
}
