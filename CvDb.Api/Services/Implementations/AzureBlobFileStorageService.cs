using Azure.Identity;
using Azure.Storage.Blobs;
using CvDb.Api.Services.Interfaces;

namespace CvDb.Api.Services.Implementations;

public class AzureBlobFileStorageService(IConfiguration configuration) : IFileStorageService
{
    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var accountName = configuration["Storage:AccountName"];
        var containerName = configuration["Storage:ContainerName"];

        if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(containerName))
        {
            throw new InvalidOperationException("Storage:AccountName and Storage:ContainerName must be configured.");
        }

        var accountUri = new Uri($"https://{accountName}.blob.core.windows.net");
        var blobServiceClient = new BlobServiceClient(accountUri, new DefaultAzureCredential());
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var safeFileName = Path.GetFileName(file.FileName);
        var uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}";
        var blobClient = containerClient.GetBlobClient(uniqueFileName);

        await using var stream = file.OpenReadStream();
        await blobClient.UploadAsync(stream, overwrite: false, cancellationToken);

        return blobClient.Uri.ToString();
    }
}
