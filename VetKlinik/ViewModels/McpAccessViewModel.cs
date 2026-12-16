namespace VetKlinik.ViewModels;

public class McpAccessViewModel
{
    // Sadece anahtar yeni üretildiğinde dolu
    public string? NewToken { get; set; }

    public DateTime? CreatedAt { get; set; }

    public string ServerUrl { get; set; } = string.Empty;

    public bool HasToken => CreatedAt.HasValue;
}
