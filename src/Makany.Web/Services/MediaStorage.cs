namespace Makany.Web.Services;

public interface IMediaStorage
{
    Task<(bool Ok, string? Url, string? Error)> SaveAsync(IFormFile file, string folder);
    void Delete(string? url);
}

/// <summary>Stores uploaded media under wwwroot/uploads and validates type and size (FR-45).</summary>
public class MediaStorage : IMediaStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg", ".mp4", ".webm"
    };

    private const long MaxBytes = 25 * 1024 * 1024; // 25 MB

    private readonly IWebHostEnvironment _env;

    public MediaStorage(IWebHostEnvironment env) => _env = env;

    public async Task<(bool Ok, string? Url, string? Error)> SaveAsync(IFormFile file, string folder)
    {
        if (file is null || file.Length == 0)
            return (false, null, Resources.Strings.Get("Choose a file to upload."));

        if (file.Length > MaxBytes)
            return (false, null, Resources.Strings.Get("The file is larger than 25 MB."));

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            return (false, null, Resources.Strings.Get("Only images (jpg, png, webp, gif, svg) and videos (mp4, webm) are allowed."));

        folder = string.IsNullOrWhiteSpace(folder) ? "misc" : folder.Trim().ToLowerInvariant();
        var relativeFolder = Path.Combine("uploads", folder);
        var absoluteFolder = Path.Combine(_env.WebRootPath, relativeFolder);
        Directory.CreateDirectory(absoluteFolder);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var absolutePath = Path.Combine(absoluteFolder, fileName);
        await using (var stream = File.Create(absolutePath))
        {
            await file.CopyToAsync(stream);
        }

        return (true, "/" + Path.Combine(relativeFolder, fileName).Replace('\\', '/'), null);
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        var absolutePath = Path.Combine(_env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(absolutePath))
            File.Delete(absolutePath);
    }
}
