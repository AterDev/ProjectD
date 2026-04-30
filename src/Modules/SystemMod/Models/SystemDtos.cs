namespace SystemMod.Models;

public class SystemRoleFilter : FilterBase
{
    public string? Keyword { get; set; }
}

public class SystemUserFilter : FilterBase
{
    public string? Keyword { get; set; }

    public Guid? RoleId { get; set; }

    public bool? Disabled { get; set; }
}

public class SystemRoleCreateDto
{
    [Required]
    [StringLength(64, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsSystem { get; set; }
}

public class SystemRoleUpdateDto
{
    [StringLength(120, MinimumLength = 2)]
    public string? DisplayName { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class SystemUserCreateDto
{
    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string RealName { get; set; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    [MinLength(1)]
    public List<Guid> RoleIds { get; set; } = [];
}

public class SystemUserUpdateDto
{
    [StringLength(120, MinimumLength = 2)]
    public string? RealName { get; set; }

    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    public bool? Disabled { get; set; }

    public List<Guid>? RoleIds { get; set; }
}

public class SystemLoginDto
{
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(64)]
    public string? UserName { get; set; }

    [Required]
    [StringLength(60, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;
}

public class SystemRoleDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    public int UserCount { get; set; }

    public DateTimeOffset CreatedTime { get; set; }
}

public class SystemUserDto
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string RealName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public bool Disabled { get; set; }

    public DateTimeOffset? LastLoginTime { get; set; }

    public string[] Roles { get; set; } = [];

    public DateTimeOffset CreatedTime { get; set; }
}
