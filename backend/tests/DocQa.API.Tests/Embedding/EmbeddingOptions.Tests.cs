using System.ComponentModel.DataAnnotations;
using DocQa.API.Embeddings;

namespace DocQa.API.Tests.Embedding;
public class EmbeddingOptionsTests
{
    private static bool IsValid(EmbeddingOptions options)
    {
        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(
            options, new ValidationContext(options), results, validateAllProperties: true);
    }

    [Fact]
    public void Defaults_UseGeminiModelWith1536Dimensions()
    {
        var options = new EmbeddingOptions();
        Assert.Equal("gemini-embedding-001", options.Model);
        Assert.Equal(1536, options.Dimensions);
        Assert.Equal(64, options.BatchSize);
    }

    [Fact]
    public void Validation_Fails_WhenApiKeyMissing()
        => Assert.False(IsValid(new EmbeddingOptions { ApiKey = "" }));

    [Theory]
    [InlineData(0)]
    [InlineData(3073)]
    public void Validation_Fails_WhenDimensionsOutOfRange(int dimensions)
        => Assert.False(IsValid(new EmbeddingOptions { ApiKey = "test", Dimensions = dimensions }));

    [Fact]
    public void Validation_Passes_WithKeyAndDefaults()
        => Assert.True(IsValid(new EmbeddingOptions { ApiKey = "test" }));
}