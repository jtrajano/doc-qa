using DocQa.API.Embeddings;
using Microsoft.Extensions.AI;

namespace DocQa.API.Tests.Embedding;
public class RetryingEmbeddingGeneratorTests
{
    private sealed class TransientException : Exception;

    // Fails the first N calls, then delegates to a working inner generator.
    private sealed class FlakyGenerator(int failures, Exception error)
        : IEmbeddingGenerator<string, Embedding<float>>
    {
        private readonly FakeEmbeddingGenerator _ok = new(8);
        public int Calls { get; private set; }

        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Calls <= failures) throw error;
            return _ok.GenerateAsync(values, options, cancellationToken);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }

    private static RetryingEmbeddingGenerator Create(
        IEmbeddingGenerator<string, Embedding<float>> inner, int maxRetries, List<TimeSpan> delays)
        => new(inner, maxRetries, TimeSpan.FromSeconds(1),
               ex => ex is TransientException,
               (d, _) => { delays.Add(d); return Task.CompletedTask; });   // no real waiting

    [Fact]
    public async Task RetriesTransientFailures_ThenSucceeds()
    {
        var flaky = new FlakyGenerator(failures: 2, new TransientException());
        var sut = Create(flaky, maxRetries: 3, []);

        var result = await sut.GenerateAsync(["a"]);

        Assert.Single(result);
        Assert.Equal(3, flaky.Calls);          // 2 failures + 1 success
    }

    [Fact]
    public async Task GivesUp_AfterMaxRetries()
    {
        var flaky = new FlakyGenerator(failures: 99, new TransientException());
        var sut = Create(flaky, maxRetries: 2, []);

        await Assert.ThrowsAsync<TransientException>(() => sut.GenerateAsync(["a"]));
        Assert.Equal(3, flaky.Calls);          // 1 try + 2 retries
    }

    [Fact]
    public async Task DoesNotRetry_NonTransientErrors()
    {
        var flaky = new FlakyGenerator(failures: 99, new ArgumentException("bad input"));
        var sut = Create(flaky, maxRetries: 3, []);

        await Assert.ThrowsAsync<ArgumentException>(() => sut.GenerateAsync(["a"]));
        Assert.Equal(1, flaky.Calls);
    }

    [Fact]
    public async Task BackoffDoublesEachAttempt()
    {
        var delays = new List<TimeSpan>();
        var flaky = new FlakyGenerator(failures: 3, new TransientException());
        var sut = Create(flaky, maxRetries: 3, delays);

        await sut.GenerateAsync(["a"]);

        Assert.Equal(
            [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)],
            delays);
    }
}