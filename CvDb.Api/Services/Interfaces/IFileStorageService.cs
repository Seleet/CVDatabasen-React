namespace CvDb.Api.Services.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
}
