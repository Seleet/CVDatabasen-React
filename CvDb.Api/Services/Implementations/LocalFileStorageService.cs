using CvDb.Api.Services.Interfaces;

namespace CvDb.Api.Services.Implementations;

public class LocalFileStorageService(IWebHostEnvironment environment) : IFileStorageService
{
    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var webRootPath = environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(environment.ContentRootPath, "wwwroot");
        }

        var uploadsDirectory = Path.Combine(webRootPath, "uploads");
        Directory.CreateDirectory(uploadsDirectory);

        var safeFileName = Path.GetFileName(file.FileName);
        var uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}";
        var fullPath = Path.Combine(uploadsDirectory, uniqueFileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew);
        await file.CopyToAsync(stream, cancellationToken);

        return $"/uploads/{uniqueFileName}";
    }
}
