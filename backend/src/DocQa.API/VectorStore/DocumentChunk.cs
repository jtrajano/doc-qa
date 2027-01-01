namespace DocQa.API.VectorStore;

public record DocumentChunk(
    Guid DocumentId,
    int ChunkIndex,
    int[] PageNumbers,
    string Text,
    ReadOnlyMemory<float> Embedding);