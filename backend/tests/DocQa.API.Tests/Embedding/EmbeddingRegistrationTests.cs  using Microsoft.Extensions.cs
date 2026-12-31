using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DocQa.API.Embeddings;

namespace DocQa.API.Tests.Embedding;
public class EmbeddingRegistrationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddEmbeddings(config).BuildServiceProvider();
    }

    [Fact]
    public void ResolvesService_WhenConfigIsValid()
    {
        using var sp = Build(new() { ["Embedding:ApiKey"] = "test" });

        Assert.NotNull(sp.GetRequiredService<EmbeddingService>());
    }

    [Fact]
    public void Throws_WhenApiKeyMissing()
    {
        using var sp = Build(new() { ["Embedding:Model"] = "gemini-embedding-001" });

        Assert.Throws<OptionsValidationException>(
            () => sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value);
    }
}