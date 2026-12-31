using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;


namespace DocQa.API.Embeddings;
public sealed class EmbeddingService(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IOptions<EmbeddingOptions> options)
{
    public async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var results = new List<ReadOnlyMemory<float>>(texts.Count);

        foreach (var batch in texts.Chunk(settings.BatchSize))
        {
            var generated = await generator.GenerateAsync(
                batch,
                new EmbeddingGenerationOptions { Dimensions = settings.Dimensions },
                cancellationToken);

            if (generated.Count != batch.Length)
                throw new InvalidOperationException(
                    $"Expected {batch.Length} embeddings but received {generated.Count}.");

            results.AddRange(generated.Select(e => e.Vector));
        }

        return results;
    }
}