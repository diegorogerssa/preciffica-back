using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DomainImageUploadResult = Domain.Services.ImageUploadResult;

namespace Infrastructure.Services;

public class CloudinaryService : IImageStorageService
{
    private readonly Cloudinary? _cloudinary;
    private readonly ILogger<CloudinaryService> _logger;

    public CloudinaryService(IConfiguration configuration, ILogger<CloudinaryService> logger)
    {
        _logger = logger;

        var cloudName = configuration["CLOUDINARY_CLOUD_NAME"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_CLOUD_NAME");
        var apiKey = configuration["CLOUDINARY_API_KEY"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_API_KEY");
        var apiSecret = configuration["CLOUDINARY_API_SECRET"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_API_SECRET");

        if (!string.IsNullOrWhiteSpace(cloudName)
            && !string.IsNullOrWhiteSpace(apiKey)
            && !string.IsNullOrWhiteSpace(apiSecret))
        {
            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
        }
    }

    public async Task<DomainImageUploadResult> UploadImageAsync(
        Stream fileStream,
        string fileName,
        int ownerId,
        CancellationToken cancellationToken = default,
        string folder = "recipes")
    {
        if (_cloudinary == null)
        {
            throw new InvalidOperationException("Credenciais do Cloudinary não estão configuradas.");
        }

        var safeFolder = folder?.ToLowerInvariant() switch
        {
            "store" => "store",
            "categories" => "categories",
            _ => "recipes"
        };

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = $"preciffica/users/{ownerId}/{safeFolder}",
            Transformation = new Transformation().Width(1000).Crop("limit").Quality("auto")
        };

        if (ext == ".png")
        {
            uploadParams.Format = "png";
        }
        else if (ext == ".webp")
        {
            uploadParams.Format = "webp";
        }

        var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
        if (result.Error != null)
        {
            throw new InvalidOperationException($"Falha no upload para o Cloudinary: {result.Error.Message}");
        }

        return new DomainImageUploadResult(result.SecureUrl.ToString(), result.PublicId);
    }

    public async Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default)
    {
        if (_cloudinary == null || string.IsNullOrWhiteSpace(publicId))
        {
            return;
        }

        try
        {
            var deletionParams = new DeletionParams(publicId);
            var result = await _cloudinary.DestroyAsync(deletionParams);
            if (result.Error != null)
            {
                _logger.LogWarning("Falha ao remover imagem {PublicId} no Cloudinary: {Message}", publicId, result.Error.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erro inesperado ao remover imagem {PublicId} no Cloudinary.", publicId);
        }
    }
}
