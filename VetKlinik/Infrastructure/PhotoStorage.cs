namespace VetKlinik.Infrastructure;

// Evcil hayvan fotoğraflarını wwwroot/uploads/pets klasörüne kaydeder
public class PhotoStorage(IWebHostEnvironment env)
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    public static string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return null;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Sadece JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.";

        if (file.Length > MaxBytes)
            return "Fotoğraf en fazla 2 MB olabilir.";

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var folder = Path.Combine(env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        // Dosya adını kullanıcıdan almıyorum, rastgele isim veriyorum
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath) || !relativePath.StartsWith("/uploads/pets/"))
            return;

        var fullPath = Path.Combine(env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }
}
