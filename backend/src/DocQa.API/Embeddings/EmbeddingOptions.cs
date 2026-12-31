using System.ComponentModel.DataAnnotations;

namespace DocQa.API.Embeddings;
public sealed class EmbeddingOptions
{
    public const string SectionName = "Embedding";

    [Required] public string ApiKey { get; set; } = string.Empty;
    [Required] public string Model { get; set; } = "gemini-embedding-001";
    public string? Endpoint { get; set; }   // optional override, e.g. Google's OpenAI-compatible URL
    [Range(1, 3072)] public int Dimensions { get; set; } = 1536;
    [Range(1, 100)] public int BatchSize { get; set; } = 64;
    [Range(0, 10)]    public int MaxRetries { get; set; } = 3;
    [Range(100, 60000)] public int RetryBaseDelayMs { get; set; } = 2000;
}