using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;

namespace DocQa.API.Embeddings;

public static class EmbeddingServiceCollectionExtensions
{
    public static IServiceCollection AddEmbeddings(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmbeddingOptions>()
            .Bind(configuration.GetSection(EmbeddingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
        {
            var o = sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value;

            var clientOptions = new OpenAIClientOptions
            {
                RetryPolicy = new ClientRetryPolicy(maxRetries: 0)   // we retry ourselves
            };
            if (!string.IsNullOrWhiteSpace(o.Endpoint))
                clientOptions.Endpoint = new Uri(o.Endpoint);

            var client = new OpenAIClient(new ApiKeyCredential(o.ApiKey), clientOptions);
            var generator = client.GetEmbeddingClient(o.Model).AsIEmbeddingGenerator();

            return new RetryingEmbeddingGenerator(
                generator,
                o.MaxRetries,
                TimeSpan.FromMilliseconds(o.RetryBaseDelayMs),
                EmbeddingRetry.IsTransient);
        });

        services.AddSingleton<EmbeddingService>();
        return services;
    }
}