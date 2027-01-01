using Npgsql;
using Pgvector;

namespace DocQa.API.VectorStore;

public class PgVectorStore(NpgsqlDataSource dataSource, int dimensions) : IVectorStore
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand($"""
            CREATE EXTENSION IF NOT EXISTS vector;
            CREATE TABLE IF NOT EXISTS document_chunks (
                document_id  uuid    NOT NULL,
                chunk_index  int     NOT NULL,
                page_numbers int[]   NOT NULL,
                content      text    NOT NULL,
                embedding    vector({dimensions}) NOT NULL,
                PRIMARY KEY (document_id, chunk_index)
            );
            """, conn);
        await cmd.ExecuteNonQueryAsync(ct);
        await conn.ReloadTypesAsync(); // so Npgsql sees the new vector type
    }

    public async Task UpsertAsync(IReadOnlyList<DocumentChunk> chunks, CancellationToken ct = default)
    {
        if (chunks.Count == 0) return;

        await using var batch = dataSource.CreateBatch(); // runs as one transaction
        foreach (var c in chunks)
        {
            batch.BatchCommands.Add(new NpgsqlBatchCommand("""
                INSERT INTO document_chunks
                    (document_id, chunk_index, page_numbers, content, embedding)
                VALUES ($1, $2, $3, $4, $5)
                ON CONFLICT (document_id, chunk_index) DO UPDATE SET
                    page_numbers = EXCLUDED.page_numbers,
                    content      = EXCLUDED.content,
                    embedding    = EXCLUDED.embedding
                """)
            {
                Parameters =
                {
                    new() { Value = c.DocumentId },
                    new() { Value = c.ChunkIndex },
                    new() { Value = c.PageNumbers },
                    new() { Value = c.Text },
                    new() { Value = new Vector(c.Embedding) }
                }
            });
        }
        await batch.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand(
            "DELETE FROM document_chunks WHERE document_id = $1");
        cmd.Parameters.Add(new() { Value = documentId });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding, int topK, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("""
            SELECT document_id, chunk_index, page_numbers, content, embedding,
                   1 - (embedding <=> $1) AS score
            FROM document_chunks
            ORDER BY embedding <=> $1
            LIMIT $2
            """);
        cmd.Parameters.Add(new() { Value = new Vector(queryEmbedding) });
        cmd.Parameters.Add(new() { Value = topK });

        var results = new List<SearchResult>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var chunk = new DocumentChunk(
                reader.GetGuid(0),
                reader.GetInt32(1),
                reader.GetFieldValue<int[]>(2),
                reader.GetString(3),
                reader.GetFieldValue<Vector>(4).Memory);
            results.Add(new SearchResult(chunk, reader.GetDouble(5)));
        }
        return results;
    }
}