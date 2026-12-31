# Embedding generation (JEF-19)

## Overview
`EmbeddingService` turns text chunks into vectors. It depends only on
`IEmbeddingGenerator<string, Embedding<float>>`, so the provider can be swapped by config.

## Current provider
- Gemini `gemini-embedding-001`, called through Google's OpenAI-compatible endpoint
  with the OpenAI .NET client.
- Dimensions: **1536** (the model's default is 3072; shortened via the `dimensions` setting).
- The vector store column MUST match `Embedding:Dimensions`. Changing the model or the
  dimensions means re-embedding all stored chunks.
- Max input per text: 2048 tokens (keep chunks well below this).

## Configuration (`Embedding` section)
| Key | Default | Notes |
|---|---|---|
| ApiKey | (none, required) | Secret. Never put it in appsettings.json. |
| Model | gemini-embedding-001 | |
| Endpoint | (none) | Set to https://generativelanguage.googleapis.com/v1beta/openai/ |
| Dimensions | 1536 | Range 1-3072 |
| BatchSize | 64 | Texts per request |
| MaxRetries | 3 | For 408/429/5xx and network errors |
| RetryBaseDelayMs | 2000 | Doubles on each retry |

The app fails at startup if the configuration is invalid.

## Setup
1. Create an API key in Google AI Studio.
2. From the API project folder:
   `dotnet user-secrets init`
   `dotnet user-secrets set "Embedding:ApiKey" "<your key>"`
3. Put the other settings in appsettings.json.

## Tests
- `dotnet test --filter "Category!=Integration"` uses `FakeEmbeddingGenerator` (no network).
- The provider smoke test needs `GEMINI_API_KEY` in the environment and calls the real API once.

## Notes
- Free tier has per-project rate limits; retries handle occasional 429s.
- Free-tier content may be used by Google to improve its products. Use non-sensitive documents only.

## Design: decorator pattern

`EmbeddingService` depends only on `IEmbeddingGenerator`. `AddEmbeddings()` wraps the real
generator in a retrying decorator, so retry logic is separate from the provider.

```mermaid
classDiagram
    direction TB

    class IEmbeddingGenerator {
        <<interface>>
        +GenerateAsync(values, options, ct)
    }
    class DelegatingEmbeddingGenerator {
        <<abstract>>
        #InnerGenerator
    }
    class RetryingEmbeddingGenerator {
        -maxRetries
        -baseDelay
        -isTransient
        +GenerateAsync(values, options, ct)
    }
    class FakeEmbeddingGenerator {
        +CallCount
        +GenerateAsync(values, options, ct)
    }
    class OpenAIGenerator["OpenAI generator (AsIEmbeddingGenerator)"]
    class EmbeddingService {
        +EmbedAsync(texts, ct)
    }
    class AddEmbeddings["AddEmbeddings()"]

    IEmbeddingGenerator <|.. DelegatingEmbeddingGenerator
    IEmbeddingGenerator <|.. FakeEmbeddingGenerator
    IEmbeddingGenerator <|.. OpenAIGenerator
    DelegatingEmbeddingGenerator <|-- RetryingEmbeddingGenerator
    RetryingEmbeddingGenerator o-- IEmbeddingGenerator : wraps inner
    EmbeddingService ..> IEmbeddingGenerator : uses
    AddEmbeddings ..> RetryingEmbeddingGenerator : creates
```

Note: `IEmbeddingGenerator` is `IEmbeddingGenerator<string, Embedding<float>>` in code. Mermaid
class diagrams handle nested generics poorly, so the diagram uses the short name.