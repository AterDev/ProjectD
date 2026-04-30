namespace Entity.SystemMod;

[Index(nameof(TenantId), nameof(Name), IsUnique = true)]
public class SystemRole : EntityBase
{
    [MaxLength(64)]
    public required string Name { get; set; }

    [MaxLength(120)]
    public required string DisplayName { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    public List<SystemUserRole> UserRoles { get; set; } = [];
}

[Index(nameof(TenantId), nameof(UserName), IsUnique = true)]
[Index(nameof(TenantId), nameof(Email), IsUnique = true)]
public class SystemUser : EntityBase
{
    [MaxLength(64)]
    public required string UserName { get; set; }

    [MaxLength(256)]
    public required string Email { get; set; }

    [MaxLength(120)]
    public required string RealName { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    [MaxLength(256)]
    public required string PasswordHash { get; set; }

    [MaxLength(256)]
    public required string PasswordSalt { get; set; }

    public bool Disabled { get; set; }

    public DateTimeOffset? LastLoginTime { get; set; }

    [MaxLength(64)]
    public string? LastLoginIp { get; set; }

    public List<SystemUserRole> UserRoles { get; set; } = [];
}

[Index(nameof(SystemUserId), nameof(SystemRoleId), IsUnique = true)]
public class SystemUserRole : EntityBase
{
    public Guid SystemUserId { get; set; }

    public SystemUser? SystemUser { get; set; }

    public Guid SystemRoleId { get; set; }

    public SystemRole? SystemRole { get; set; }
}
