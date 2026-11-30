namespace LostandFoundWEB.Services;

public interface IPhotoService
{
    string? Validate(IFormFile? file);
    Task<string> SaveItemPhotoAsync(IFormFile file);
    Task<string> SaveProofAsync(IFormFile file);
    string? GetProofPath(string? fileName);
    void DeleteItemPhoto(string? webPath);
    void DeleteProof(string? fileName);
}

public class PhotoService : IPhotoService
{
    private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long MaxBytes = 5 * 1024 * 1024;
    private readonly IWebHostEnvironment _env;

    public PhotoService(IWebHostEnvironment env) => _env = env;

    private string ItemDir => Path.Combine(_env.WebRootPath, "uploads", "items");
    private string ProofDir => Path.Combine(_env.ContentRootPath, "PrivateUploads", "claims");

    public string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;
        if (file.Length > MaxBytes) return "The photo must be 5 MB or smaller.";
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Allowed.Contains(ext) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return "Only JPG, PNG, GIF or WEBP images are allowed.";
        return null;
    }

    public async Task<string> SaveItemPhotoAsync(IFormFile file)
        => "/uploads/items/" + await SaveAsync(file, ItemDir);

    public Task<string> SaveProofAsync(IFormFile file) => SaveAsync(file, ProofDir);

    public string? GetProofPath(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;
        var path = Path.Combine(ProofDir, Path.GetFileName(fileName));
        return File.Exists(path) ? path : null;
    }

    public void DeleteItemPhoto(string? webPath)
    {
        if (string.IsNullOrEmpty(webPath)) return;
        var path = Path.Combine(ItemDir, Path.GetFileName(webPath));
        if (File.Exists(path)) File.Delete(path);
    }

    public void DeleteProof(string? fileName)
    {
        var path = GetProofPath(fileName);
        if (path != null) File.Delete(path);
    }

    private static async Task<string> SaveAsync(IFormFile file, string dir)
    {
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = new FileStream(Path.Combine(dir, name), FileMode.Create);
        await file.CopyToAsync(stream);
        return name;
    }
}
