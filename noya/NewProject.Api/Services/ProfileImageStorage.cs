using Microsoft.AspNetCore.Http;

namespace NewProject.Api.Services;

public sealed class ProfileImageStorage
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp"
        };

    private readonly IWebHostEnvironment _environment;

    public ProfileImageStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0 || file.Length > MaxFileSize)
            throw new InvalidOperationException("Profile images must be between 1 byte and 5 MB.");

        if (!AllowedTypes.TryGetValue(file.ContentType, out var extension))
            throw new InvalidOperationException("Profile images must be JPEG, PNG, or WebP files.");

        var directory = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(directory, fileName);

        await using var stream = File.Create(path);
        await file.CopyToAsync(stream, ct);

        return $"/uploads/profiles/{fileName}";
    }
}
