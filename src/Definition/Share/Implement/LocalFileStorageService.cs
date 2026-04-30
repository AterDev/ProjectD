using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Share.Exceptions;
using Share.Models;

namespace Share.Implement;

public class LocalFileStorageService(
    IOptions<LocalStorageOption> options,
    IHostEnvironment environment
)
{
    private readonly LocalStorageOption _options = options.Value;
    private readonly string _contentRootPath = environment.ContentRootPath;

    public string RootPath => Path.IsPathRooted(_options.RootPath)
        ? _options.RootPath
        : Path.GetFullPath(Path.Combine(_contentRootPath, _options.RootPath));

    public string RequestPath => _options.RequestPath.StartsWith('/')
        ? _options.RequestPath
        : $"/{_options.RequestPath}";

    public async Task<UploadResult> SaveImageAsync(
        IFormFile file,
        string category,
        CancellationToken cancellationToken = default
    )
    {
        ValidateImage(file);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var folder = Path.Combine(RootPath, category, DateTime.UtcNow.ToString("yyyy"), DateTime.UtcNow.ToString("MM"));
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.CreateVersion7():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream, cancellationToken);

        var relativePath = Path.GetRelativePath(RootPath, fullPath).Replace("\\", "/");
        var url = $"{RequestPath}/{relativePath}";
        return new UploadResult
        {
            FilePath = relativePath,
            Url = url,
        };
    }

    private void ValidateImage(IFormFile file)
    {
        if (file.Length <= 0)
        {
            throw new BusinessException("Uploaded file is empty.", StatusCodes.Status400BadRequest);
        }

        if (file.Length > _options.MaxFileSizeMb * 1024 * 1024)
        {
            throw new BusinessException("Uploaded file is too large.", StatusCodes.Status400BadRequest);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.Equals(extension, ".svg", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException("SVG images are not supported.", StatusCodes.Status400BadRequest);
        }

        if (!_options.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessException("Unsupported image type.", StatusCodes.Status400BadRequest);
        }

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException("Unsupported image content type.", StatusCodes.Status400BadRequest);
        }
    }
}
