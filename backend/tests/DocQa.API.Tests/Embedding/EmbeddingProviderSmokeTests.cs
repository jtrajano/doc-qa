using DocQa.API.Embeddings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocQa.API.Tests.Embedding;
public class EmbeddingProviderSmokeTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task RealProvider_ReturnsConfiguredDimensions()
    {
        var key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrEmpty(key)) return;   // no key, nothing to verify

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Embedding:ApiKey"] = key,
            ["Embedding:Endpoint"] = "https://generativelanguage.googleapis.com/v1beta/openai/",
            ["Embedding:Model"] = "gemini-embedding-001",
            ["Embedding:Dimensions"] = "1536",
        }).Build();

        using var sp = new ServiceCollection().AddEmbeddings(config).BuildServiceProvider();
        var result = await sp.GetRequiredService<EmbeddingService>().EmbedAsync(["hello world", "second chunk"]);

        Assert.Equal(2, result.Count);
        Assert.Equal(1536, result[0].Length);

        var length = Math.Sqrt(result[0].ToArray().Sum(x => (double)x * x));
        Assert.InRange(length, 0.99, 1.01);
    }
}