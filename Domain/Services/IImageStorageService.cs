namespace Domain.Services;

public record ImageUploadResult(string Url, string PublicId);

public interface IImageStorageService
{
    Task<ImageUploadResult> UploadImageAsync(
        Stream fileStream,
        string fileName,
        int ownerId,
        CancellationToken cancellationToken = default,
        string folder = "recipes");

    Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default);
}
