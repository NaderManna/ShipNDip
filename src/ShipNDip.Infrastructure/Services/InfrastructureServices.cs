using Microsoft.Extensions.Options;
using ShipNDip.Application.Common.Interfaces;

namespace ShipNDip.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class FileStorageOptions
{
    /// <summary>Physical folder that is served as static files (the Web project's wwwroot).</summary>
    public string RootPath { get; set; } = string.Empty;
}

/// <summary>Saves uploaded files under wwwroot/uploads. Could be swapped for cloud storage via IFileStorage.</summary>
public sealed class LocalFileStorage(IOptions<FileStorageOptions> options) : IFileStorage
{
    private const string UploadsFolder = "uploads";
    private static readonly HashSet<string> AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    public async Task<string> SaveAsync(FileUpload file, string folder, CancellationToken ct = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException($"File type '{extension}' is not allowed.");

        var directory = Path.Combine(options.Value.RootPath, UploadsFolder, folder);
        Directory.CreateDirectory(directory);

        // Never trust the user's file name: generate our own.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using (var target = File.Create(Path.Combine(directory, fileName)))
            await file.Content.CopyToAsync(target, ct);

        return $"/{UploadsFolder}/{folder}/{fileName}";
    }

    public Task DeleteAsync(string? fileUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl) || !fileUrl.StartsWith($"/{UploadsFolder}/", StringComparison.Ordinal))
            return Task.CompletedTask;

        var root = Path.GetFullPath(options.Value.RootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, fileUrl.TrimStart('/')));

        // Guard against path traversal ("../") so only files inside wwwroot/uploads can be deleted.
        if (fullPath.StartsWith(Path.Combine(root, UploadsFolder), StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}
