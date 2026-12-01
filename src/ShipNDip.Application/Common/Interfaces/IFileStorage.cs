namespace ShipNDip.Application.Common.Interfaces;

/// <summary>A file sent by the user, without any dependency on ASP.NET Core's IFormFile.</summary>
public sealed record FileUpload(Stream Content, string FileName, string ContentType, long Length);

/// <summary>Stores uploaded files (product images) and returns a public URL for them.</summary>
public interface IFileStorage
{
    Task<string> SaveAsync(FileUpload file, string folder, CancellationToken ct = default);
    Task DeleteAsync(string? fileUrl, CancellationToken ct = default);
}
