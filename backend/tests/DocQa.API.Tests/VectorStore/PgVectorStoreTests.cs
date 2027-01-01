using DocQa.API.VectorStore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Pgvector;
using Xunit;

public class PgVectorStoreTests : IAsyncLifetime
{
    private const int Dimensions = 1536;
    private readonly Guid _docId = Guid.NewGuid();
    private NpgsqlDataSource _dataSource = null!;
    private PgVectorStore _store = null!;

    public async Task InitializeAsync()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<PgVectorStoreTests>()
            .AddEnvironmentVariables()
            .Build();

        var cs = config["DOCQA_TEST_DB"]
            ?? throw new InvalidOperationException("Set DOCQA_TEST_DB");
        var builder = new NpgsqlDataSourceBuilder(cs);
        builder.UseVector();
        _dataSource = builder.Build();
        _store = new PgVectorStore(_dataSource, Dimensions);
        await _store.InitializeAsync();
    }

    [Fact]
    public async Task Upsert_Search_Delete_RoundTrip()
    {
        await _store.UpsertAsync([Chunk(0, "old"), Chunk(1, "other")]);
        await _store.UpsertAsync([Chunk(0, "new")]);   // same key: update

        var results = await _store.SearchAsync(Vector(0), topK: 10);

        Assert.Equal(2, results.Count);
        Assert.Equal("new", results[0].Chunk.Text);
        Assert.Equal([1], results[0].Chunk.PageNumbers);
        Assert.True(results[0].Score > results[1].Score);

        await _store.DeleteByDocumentIdAsync(_docId);
        Assert.Empty(await _store.SearchAsync(Vector(0), topK: 10));
    }

    public async Task DisposeAsync()
    {
        await _store.DeleteByDocumentIdAsync(_docId);
        await _dataSource.DisposeAsync();
    }

    private DocumentChunk Chunk(int index, string text) =>
        new(_docId, index, [1], text, Vector(index));

    // One-hot vector: 1 at one position, 0 elsewhere
    private static ReadOnlyMemory<float> Vector(int hot)
    {
        var v = new float[Dimensions];
        v[hot] = 1f;
        return v;
    }
}