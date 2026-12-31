using System.ClientModel;
using Microsoft.Extensions.AI;

namespace DocQa.API.Embeddings;
public sealed class RetryingEmbeddingGenerator(
    IEmbeddingGenerator<string, Embedding<float>> inner,
    int maxRetries,
    TimeSpan baseDelay,
    Func<Exception, bool> isTransient,
    Func<TimeSpan, CancellationToken, Task>? delay = null)
    : DelegatingEmbeddingGenerator<string, Embedding<float>>(inner)
{
    private readonly Func<TimeSpan, CancellationToken, Task> _delay =
        delay ?? ((t, ct) => Task.Delay(t, ct));

    public override async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var inputs = values.ToList();   // enumerate once so a retry resends the same items

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await base.GenerateAsync(inputs, options, cancellationToken);
            }
            catch (Exception ex) when (attempt < maxRetries && isTransient(ex)
                                       && !cancellationToken.IsCancellationRequested)
            {
                await _delay(baseDelay * Math.Pow(2, attempt), cancellationToken);
            }
        }
    }
}

public static class EmbeddingRetry
{
    // 429 = rate limited; 408/5xx = temporary server trouble; HttpRequestException = network blip.
    public static bool IsTransient(Exception ex) =>
        ex is ClientResultException { Status: 408 or 429 or >= 500 } or HttpRequestException;
}