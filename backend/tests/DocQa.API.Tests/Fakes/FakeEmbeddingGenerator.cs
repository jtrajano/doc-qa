using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.AI;

public sealed class FakeEmbeddingGenerator(int dimension)
    : IEmbeddingGenerator<string, Embedding<float>>
{
    public int CallCount { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, 
        EmbeddingGenerationOptions? options = null, 
        CancellationToken cancellationToken = default)
    {
        CallCount++;

        var result = new GeneratedEmbeddings<Embedding<float>>();
        foreach (var value in values)
            result.Add(new Embedding<float>(Vectorize(value)));

        return Task.FromResult(result);

    }

    private float[] Vectorize(string text)
    {
        var seed = BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0);
        var rng = new Random(seed);
        var vector = new float[dimension];
        double sumSquares = 0;
        for (var i = 0; i < dimension; i++)
        {
            vector[i] = (float)(rng.NextDouble() * 2 - 1); // Random float between -1 and 1
            sumSquares += vector[i] * vector[i];
        }
        var norm = (float) Math.Sqrt(sumSquares);
        for (var i = 0; i < dimension; i++) vector[i] /= norm; // Normalize the vector 
        return vector;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }

 }