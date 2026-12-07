using Microsoft.AspNetCore.Components.Forms;

namespace MistakeVault.Services;

public class SupabaseStorageService
{
    private readonly Supabase.Client _supabase;

    public SupabaseStorageService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public Task<string> UploadProfileImageAsync(int userId, IBrowserFile file)
        => UploadAsync("profiles", $"user-{userId}/avatar", file, maxBytes: 2 * 1024 * 1024, upsert: true);

    // we read the file into a byte[] on pick so Blazor doesn't lose the stream if the UI re-renders
    public Task<string> UploadProfileImageAsync(int userId, byte[] bytes, string fileName, string contentType)
        => UploadBytesAsync("profiles", $"user-{userId}/avatar", bytes, fileName, contentType, upsert: true);

    public Task<string> UploadMistakePhotoAsync(int userId, IBrowserFile file)
        => UploadAsync("mistakes", $"user-{userId}/{Guid.NewGuid():N}", file, maxBytes: 5 * 1024 * 1024, upsert: false);

    public Task<string> UploadMistakePhotoAsync(int userId, byte[] bytes, string fileName, string contentType)
        => UploadBytesAsync("mistakes", $"user-{userId}/{Guid.NewGuid():N}", bytes, fileName, contentType, upsert: false);

    private async Task<string> UploadAsync(
        string bucket,
        string pathWithoutExt,
        IBrowserFile file,
        long maxBytes,
        bool upsert)
    {
        await using var stream = file.OpenReadStream(maxBytes);
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        return await UploadBytesAsync(bucket, pathWithoutExt, ms.ToArray(), file.Name, file.ContentType, upsert);
    }

    private async Task<string> UploadBytesAsync(
        string bucket,
        string pathWithoutExt,
        byte[] bytes,
        string fileName,
        string contentType,
        bool upsert)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".png";

        var objectPath = $"{pathWithoutExt}{ext}";

        await _supabase.Storage
            .From(bucket)
            .Upload(bytes, objectPath, new Supabase.Storage.FileOptions
            {
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "image/png" : contentType,
                CacheControl = "3600",
                Upsert = upsert
            });

        var publicUrl = _supabase.Storage.From(bucket).GetPublicUrl(objectPath);

        // tack on a timestamp so the browser doesn't show the old cached avatar after updating
        return $"{publicUrl}?v={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
    }
}
