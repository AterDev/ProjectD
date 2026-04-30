using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Perigon.AspNetCore.Constants;
using Perigon.AspNetCore.Options;
using Perigon.AspNetCore.Services;
using Share.Constants;
using Share.Exceptions;
using Share.Models.Auth;
using SystemMod.Models;

namespace SystemMod.Managers;

public class SystemUserManager(
    TenantDbFactory dbContextFactory,
    IUserContext userContext,
    ILogger<SystemUserManager> logger,
    JwtService jwtService,
    IOptions<LoginSecurityPolicyOption> loginSecurityOptions,
    IHttpContextAccessor httpContextAccessor
) : ManagerBase<DefaultDbContext, SystemUser>(dbContextFactory, userContext, logger)
{
    private static readonly string[] DefaultRoles = [WebConst.User];
    private readonly JwtService _jwtService = jwtService;
    private readonly LoginSecurityPolicyOption _loginSecurityPolicy = loginSecurityOptions.Value;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public async Task<PageList<SystemUserDto>> ListAsync(
        SystemUserFilter filter,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAdminAccess();

        var query = ApplyTenantFilter(_dbContext.SystemUsers.AsNoTracking())
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.UserName.Contains(keyword)
                || x.Email.Contains(keyword)
                || x.RealName.Contains(keyword));
        }

        if (filter.Disabled.HasValue)
        {
            query = query.Where(x => x.Disabled == filter.Disabled.Value);
        }

        if (filter.RoleId.HasValue)
        {
            query = query.Where(x => x.UserRoles.Any(r => r.SystemRoleId == filter.RoleId.Value));
        }

        var count = await query.CountAsync(cancellationToken);
        var data = await query
            .OrderByDescending(x => x.CreatedTime)
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new SystemUserDto
            {
                Id = x.Id,
                UserName = x.UserName,
                Email = x.Email,
                RealName = x.RealName,
                AvatarUrl = x.AvatarUrl,
                Disabled = x.Disabled,
                LastLoginTime = x.LastLoginTime,
                Roles = x.UserRoles
                    .OrderBy(r => r.SystemRole!.Name)
                    .Select(r => r.SystemRole!.Name)
                    .ToArray(),
                CreatedTime = x.CreatedTime,
            })
            .ToListAsync(cancellationToken);

        return new PageList<SystemUserDto>
        {
            Count = count,
            Data = data,
            PageIndex = filter.PageIndex,
        };
    }

    public async Task<SystemUserDto> CreateAsync(
        SystemUserCreateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAdminAccess();
        ValidatePassword(dto.Password);

        var userName = dto.UserName.Trim();
        var email = dto.Email.Trim().ToLowerInvariant();

        var userNameExists = await ApplyTenantFilter(_dbContext.SystemUsers.AsNoTracking())
            .AnyAsync(x => x.UserName == userName, cancellationToken);
        if (userNameExists)
        {
            throw new BusinessException("Username already exists.", StatusCodes.Status409Conflict);
        }

        var emailExists = await ApplyTenantFilter(_dbContext.SystemUsers.AsNoTracking())
            .AnyAsync(x => x.Email == email, cancellationToken);
        if (emailExists)
        {
            throw new BusinessException("Email already exists.", StatusCodes.Status409Conflict);
        }

        var roles = await LoadRolesAsync(dto.RoleIds, cancellationToken);
        var salt = HashCrypto.BuildSalt();
        var user = new SystemUser
        {
            UserName = userName,
            Email = email,
            RealName = dto.RealName.Trim(),
            AvatarUrl = dto.AvatarUrl?.Trim(),
            PasswordSalt = salt,
            PasswordHash = HashCrypto.GeneratePwd(dto.Password, salt),
        };

        await ExecuteInTransactionAsync(async () =>
        {
            await InsertAsync(user, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var userRoles = roles.Select(role => new SystemUserRole
            {
                SystemUserId = user.Id,
                SystemRoleId = role.Id,
                TenantId = user.TenantId,
            }).ToList();
            _dbContext.SystemUserRoles.AddRange(userRoles);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return await GetUserDtoAsync(user.Id, cancellationToken)
            ?? throw new BusinessException("User not found.", StatusCodes.Status404NotFound);
    }

    public async Task UpdateAsync(
        Guid id,
        SystemUserUpdateDto dto,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAdminAccess();

        var user = await ApplyTenantFilter(_dbContext.SystemUsers)
            .Include(x => x.UserRoles)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessException("User not found.", StatusCodes.Status404NotFound);

        user.RealName = dto.RealName?.Trim() ?? user.RealName;
        user.AvatarUrl = dto.AvatarUrl?.Trim() ?? user.AvatarUrl;
        user.Disabled = dto.Disabled ?? user.Disabled;
        user.UpdatedTime = DateTimeOffset.UtcNow;

        if (dto.RoleIds is { Count: > 0 })
        {
            var roles = await LoadRolesAsync(dto.RoleIds, cancellationToken);
            _dbContext.SystemUserRoles.RemoveRange(user.UserRoles);
            user.UserRoles = roles.Select(role => new SystemUserRole
            {
                SystemUserId = user.Id,
                SystemRoleId = role.Id,
                TenantId = user.TenantId,
            }).ToList();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AccessTokenDto?> AuthorizeAsync(
        SystemLoginDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var email = dto.Email?.Trim().ToLowerInvariant();
        var userName = dto.UserName?.Trim();
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(userName))
        {
            throw new BusinessException("Username or email is required.", StatusCodes.Status400BadRequest);
        }

        if (_isMultiTenant && _userContext.TenantId == Guid.Empty)
        {
            _logger.LogWarning("Blocked local login because tenant context is missing in multi-tenant mode.");
            return null;
        }

        var user = await _dbContext.SystemUsers
            .AsNoTracking()
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .Where(x => !_isMultiTenant || x.TenantId == _userContext.TenantId)
            .FirstOrDefaultAsync(x => (!string.IsNullOrWhiteSpace(email) && x.Email == email)
                || (!string.IsNullOrWhiteSpace(userName) && x.UserName == userName), cancellationToken);

        if (user is null || !HashCrypto.Validate(dto.Password, user.PasswordSalt, user.PasswordHash) || user.Disabled)
        {
            return null;
        }

        var trackedUser = await _dbContext.SystemUsers.FirstAsync(x => x.Id == user.Id, cancellationToken);
        trackedUser.LastLoginTime = DateTimeOffset.UtcNow;
        trackedUser.LastLoginIp = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        trackedUser.UpdatedTime = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreateToken(user, user.UserRoles.Select(x => x.SystemRole!.Name).Distinct().ToArray());
    }

    public async Task<(AccessTokenDto Token, UserInfoDto UserInfo)> AuthorizeExternalAsync(
        string email,
        string? userName,
        string? realName,
        string? avatarUrl,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var normalizedUserName = string.IsNullOrWhiteSpace(userName)
            ? normalizedEmail.Split('@')[0]
            : userName.Trim();
        var normalizedRealName = string.IsNullOrWhiteSpace(realName) ? normalizedUserName : realName.Trim();

        var tenantId = await ResolveEffectiveTenantIdAsync(cancellationToken);

        var user = await _dbContext.SystemUsers
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            user = await CreateExternalUserAsync(
                tenantId,
                normalizedEmail,
                normalizedUserName,
                normalizedRealName,
                avatarUrl,
                cancellationToken
            );
        }
        else
        {
            user.RealName = normalizedRealName;
            user.AvatarUrl = avatarUrl?.Trim() ?? user.AvatarUrl;
        }

        user.LastLoginTime = DateTimeOffset.UtcNow;
        user.LastLoginIp = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        user.UpdatedTime = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(x => x.SystemRole!.Name).Distinct().ToArray();
        var token = CreateToken(user, roles);
        var userInfo = new UserInfoDto
        {
            Id = user.Id,
            Username = user.UserName,
            Email = user.Email,
            RealName = user.RealName,
            AvatarUrl = user.AvatarUrl,
            Roles = roles,
        };

        return (token, userInfo);
    }

    public async Task<UserInfoDto?> GetCurrentUserInfoAsync(CancellationToken cancellationToken = default)
    {
        if (_userContext.UserId == Guid.Empty)
        {
            return null;
        }

        var user = await ApplyTenantFilter(_dbContext.SystemUsers.AsNoTracking())
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .FirstOrDefaultAsync(x => x.Id == _userContext.UserId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        return new UserInfoDto
        {
            Id = user.Id,
            Username = user.UserName,
            Email = user.Email,
            RealName = user.RealName,
            AvatarUrl = user.AvatarUrl,
            Roles = user.UserRoles.Select(x => x.SystemRole!.Name).Distinct().ToArray(),
        };
    }

    public override Task<bool> HasPermissionAsync(Guid id)
    {
        return Task.FromResult(_userContext.IsAdmin || _userContext.UserId == id);
    }

    private async Task<SystemRole[]> LoadRolesAsync(
        IEnumerable<Guid> roleIds,
        CancellationToken cancellationToken
    )
    {
        var ids = roleIds.Distinct().ToArray();
        var query = _dbContext.SystemRoles.AsQueryable();
        if (_isMultiTenant)
        {
            query = query.Where(x => x.TenantId == _userContext.TenantId);
        }

        var roles = await query.Where(x => ids.Contains(x.Id)).ToArrayAsync(cancellationToken);
        if (roles.Length != ids.Length)
        {
            throw new BusinessException("One or more roles were not found.", StatusCodes.Status400BadRequest);
        }

        return roles;
    }

    private async Task<SystemUserDto?> GetUserDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        return await ApplyTenantFilter(_dbContext.SystemUsers.AsNoTracking())
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .Where(x => x.Id == id)
            .Select(x => new SystemUserDto
            {
                Id = x.Id,
                UserName = x.UserName,
                Email = x.Email,
                RealName = x.RealName,
                AvatarUrl = x.AvatarUrl,
                Disabled = x.Disabled,
                LastLoginTime = x.LastLoginTime,
                Roles = x.UserRoles.Select(r => r.SystemRole!.Name).Distinct().ToArray(),
                CreatedTime = x.CreatedTime,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private AccessTokenDto CreateToken(SystemUser user, string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Email, user.Email),
            new(CustomClaimTypes.TenantId, user.TenantId.ToString()),
            new(CustomClaimTypes.TenantType, nameof(Entity.TenantType.Normal)),
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return new AccessTokenDto
        {
            AccessToken = _jwtService.GetToken(claims, _jwtService.ExpiredSecond),
            RefreshToken = JwtService.GetRefreshToken(),
            ExpiresIn = _jwtService.ExpiredSecond,
            RefreshExpiresIn = _jwtService.RefreshExpiredSecond,
        };
    }

    private async Task<SystemUser> CreateExternalUserAsync(
        Guid tenantId,
        string email,
        string userName,
        string realName,
        string? avatarUrl,
        CancellationToken cancellationToken
    )
    {
        var finalUserName = userName;
        var suffix = 1;
        while (await _dbContext.SystemUsers.AnyAsync(x => x.TenantId == tenantId && x.UserName == finalUserName, cancellationToken))
        {
            finalUserName = $"{userName}{suffix++}";
        }

        var salt = HashCrypto.BuildSalt();
        var user = new SystemUser
        {
            TenantId = tenantId,
            Email = email,
            UserName = finalUserName,
            RealName = realName,
            AvatarUrl = avatarUrl?.Trim(),
            PasswordSalt = salt,
            PasswordHash = HashCrypto.GeneratePwd(HashCrypto.GetRandom(24, useLow: true, useUpp: true, useNum: true, useSpe: false), salt),
        };
        _dbContext.SystemUsers.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = await _dbContext.SystemRoles
            .Where(x => x.TenantId == tenantId && DefaultRoles.Contains(x.Name))
            .ToListAsync(cancellationToken);
        if (roles.Count == 0)
        {
            throw new BusinessException("Default user role is not configured.", StatusCodes.Status500InternalServerError);
        }

        var links = roles.Select(role => new SystemUserRole
        {
            TenantId = tenantId,
            SystemUserId = user.Id,
            SystemRoleId = role.Id,
        }).ToList();
        _dbContext.SystemUserRoles.AddRange(links);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.SystemUsers
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.SystemRole)
            .FirstAsync(x => x.Id == user.Id, cancellationToken);
    }

    private async Task<Guid> ResolveEffectiveTenantIdAsync(CancellationToken cancellationToken)
    {
        if (_userContext.TenantId != Guid.Empty)
        {
            return _userContext.TenantId;
        }

        if (_isMultiTenant)
        {
            throw new BusinessException("Tenant context is required.", StatusCodes.Status400BadRequest);
        }

        var tenantId = await _dbContext.Tenants
            .AsNoTracking()
            .OrderBy(x => x.CreatedTime)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (tenantId == Guid.Empty)
        {
            throw new BusinessException("Default tenant was not found.", StatusCodes.Status500InternalServerError);
        }

        return tenantId;
    }

    private void EnsureAdminAccess()
    {
        if (!_userContext.IsAdmin)
        {
            throw new BusinessException("Access denied.", StatusCodes.Status403Forbidden);
        }
    }

    private void ValidatePassword(string password)
    {
        var passwordRegex = _loginSecurityPolicy.PasswordLevel switch
        {
            PasswordLevel.Strict => RegexConst.StrongPasswordRegex,
            PasswordLevel.Normal => RegexConst.NormalPasswordRegex,
            _ => RegexConst.SimplePasswordRegex,
        };

        if (!Regex.IsMatch(password, passwordRegex))
        {
            throw new BusinessException("Password does not meet security policy.", StatusCodes.Status400BadRequest);
        }
    }
}
