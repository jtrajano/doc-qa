public class FakeEmbeddingGeneratorTests
{
    [Fact]
    public async Task GenerateEmbeddings_ReturnsExpectedEmbeddings()
    {
        var sut = new FakeEmbeddingGenerator(dimension: 1536); // Assuming the fake embedding generator returns embeddings of size 3
        var input = new List<string> { "test1", "test2" };
        var embeddings = await sut.GenerateAsync(input);
        Assert.Equal(input.Count, embeddings.Count);
        Assert.All(embeddings, e => Assert.Equal(1536, e.Vector.Length)); // Assuming the fake embedding returns a fixed size of 1536
    }


    [Fact]
    public async Task SameText_GiveSameVector_DifferentText_GiveDifferentVector()
    {
        var sut = new FakeEmbeddingGenerator(dimension: 1536);
        var input1 = new List<string> { "same text" };
        var input2 = new List<string> { "different text" };

        var embedding1 = await sut.GenerateAsync(input1);
        var embedding2 = await sut.GenerateAsync(input1); // Same text
        var embedding3 = await sut.GenerateAsync(input2); // Different text
        
        Assert.Equal(embedding1[0].Vector, embedding2[0].Vector); // Same text should give same vector
        Assert.NotEqual(embedding1[0].Vector, embedding3[0].Vector); // Different text should give different vector
    }
    
    [Fact]
    public async Task Vectors_AreNormalized()
    {
        var sut = new FakeEmbeddingGenerator(64);
        var r = await sut.GenerateAsync(["hello"]);
        var length = Math.Sqrt(r[0].Vector.ToArray().Sum(x=> (double)x * x));
        Assert.Equal(1.0, length, precision: 4);
    }

    [Fact]
    public async Task CallCount_TrackCalls(){
        var sut = new FakeEmbeddingGenerator(8);
        await sut.GenerateAsync(["a"]);
        await sut.GenerateAsync(["b","c"]);
        Assert.Equal(2, sut.CallCount);        
    }
}