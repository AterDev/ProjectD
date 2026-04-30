using SystemMod.Models;
using Share.Exceptions;

namespace SystemMod.Managers;

public class SystemRoleManager(
    TenantDbFactory dbContextFactory,
    IUserContext userContext,
    ILogger<SystemRoleManager> logger
) : ManagerBase<DefaultDbContext, SystemRole>(dbContextFactory, userContext, logger)
{
    public async Task<PageList<SystemRoleDto>> ListAsync(
        SystemRoleFilter filter,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyTenantFilter(_dbContext.SystemRoles.AsNoTracking());

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.Name.Contains(keyword) || x.DisplayName.Contains(keyword));
        }

        var count = await query.CountAsync(cancellationToken);
        var data = await query
            .OrderByDescending(x => x.IsSystem)
            .ThenBy(x => x.Name)
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new SystemRoleDto
            {
                Id = x.Id,
                Name = x.Name,
                DisplayName = x.DisplayName,
                Description = x.Description,
                IsSystem = x.IsSystem,
                UserCount = x.UserRoles.Count,
                CreatedTime = x.CreatedTime,
            })
            .ToListAsync(cancellationToken);

        return new PageList<SystemRoleDto>
        {
            Count = count,
            Data = data,
            PageIndex = filter.PageIndex,
        };
    }

    public async Task<SystemRoleDto> CreateAsync(
        SystemRoleCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAdminAccess();

        var name = dto.Name.Trim();
        var exists = await ApplyTenantFilter(_dbContext.SystemRoles.AsNoTracking())
            .AnyAsync(x => x.Name == name, cancellationToken);
        if (exists)
        {
            throw new BusinessException("Role already exists.", StatusCodes.Status409Conflict);
        }

        var entity = new SystemRole
        {
            Name = name,
            DisplayName = dto.DisplayName.Trim(),
            Description = dto.Description?.Trim(),
            IsSystem = dto.IsSystem,
        };

        await InsertAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new SystemRoleDto
        {
            Id = entity.Id,
            Name = entity.Name,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            IsSystem = entity.IsSystem,
            CreatedTime = entity.CreatedTime,
        };
    }

    public async Task UpdateAsync(
        Guid id,
        SystemRoleUpdateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAdminAccess();

        var role = await ApplyTenantFilter(_dbContext.SystemRoles)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessException("Role not found.", StatusCodes.Status404NotFound);

        role.DisplayName = dto.DisplayName?.Trim() ?? role.DisplayName;
        role.Description = dto.Description?.Trim() ?? role.Description;
        role.UpdatedTime = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public override Task<bool> HasPermissionAsync(Guid id)
    {
        return Task.FromResult(_userContext.IsAdmin);
    }

    private void EnsureAdminAccess()
    {
        if (!_userContext.IsAdmin)
        {
            throw new BusinessException("Access denied.", StatusCodes.Status403Forbidden);
        }
    }
}
