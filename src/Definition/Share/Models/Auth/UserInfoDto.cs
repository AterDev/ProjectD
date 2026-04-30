namespace Share.Models.Auth;

public class UserInfoDto
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? RealName { get; set; }

    public string? AvatarUrl { get; set; }

    public string[] Roles { get; set; } = [];
}
