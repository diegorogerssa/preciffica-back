using Domain.Results;
using Domain.Services;

namespace App.Controllers;

internal static class ImageUploadHelper
{
    private static readonly string[] AllowedImageContentTypes = { "image/jpeg", "image/png", "image/webp" };
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5 MB

    public static async Task<ResultsData<ImageUploadResult>> UploadValidatedAsync(
        IFormFile? file,
        IImageStorageService imageStorage,
        int ownerId,
        string folder,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return ResultsData<ImageUploadResult>.Error("Nenhum arquivo enviado.");
        }

        if (file.Length > MaxImageSizeBytes)
        {
            return ResultsData<ImageUploadResult>.Error("A imagem excede o limite máximo de 5 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension)
            || !AllowedImageContentTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            return ResultsData<ImageUploadResult>.Error("Formato de imagem inválido. Envie JPG, PNG ou WEBP.");
        }

        await using var stream = file.OpenReadStream();
        var uploaded = await imageStorage.UploadImageAsync(stream, file.FileName, ownerId, cancellationToken, folder);
        return ResultsData<ImageUploadResult>.Success(uploaded);
    }
}
