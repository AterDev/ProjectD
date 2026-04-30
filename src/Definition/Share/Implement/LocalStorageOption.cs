namespace Share.Implement;

public class LocalStorageOption
{
    public const string ConfigPath = "LocalStorage";

    public string RootPath { get; set; } = "storage";

    public string RequestPath { get; set; } = "/uploads";

    public int MaxFileSizeMb { get; set; } = 10;

    public string[] AllowedImageExtensions { get; set; } = [".png", ".jpg", ".jpeg", ".gif", ".webp"];
}
