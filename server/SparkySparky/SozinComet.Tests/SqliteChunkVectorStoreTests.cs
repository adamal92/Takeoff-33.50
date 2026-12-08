using Microsoft.Extensions.DependencyInjection;
using SozinComet.Models;
using SozinComet.Services;
using SozinComet.Storage.Sqlite;

namespace SozinComet.Tests;

public sealed class SqliteChunkVectorStoreTests
{
    [Fact]
    public async Task SearchAsync_ReturnsNearestChunksInDescendingSimilarityOrder()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        await store.InitializeAsync();

        await store.UpsertAsync(Chunk("first", [1f, 0f, 0f]));
        await store.UpsertAsync(Chunk("second", [0f, 1f, 0f]));
        await store.UpsertAsync(Chunk("third", [0.8f, 0.6f, 0f]));

        var results = await store.SearchAsync(new float[] { 1f, 0f, 0f }, 3);

        Assert.Equal(3, results.Count);
        Assert.Equal("first", results[0].Chunk.Id);
        Assert.Equal("third", results[1].Chunk.Id);
        Assert.Equal("second", results[2].Chunk.Id);
        Assert.True(results[0].Similarity!.Value > results[1].Similarity!.Value);
        Assert.True(results[1].Similarity!.Value > results[2].Similarity!.Value);
    }

    [Fact]
    public async Task SearchAsync_RespectsResultLimit()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        await store.InitializeAsync();
        await store.UpsertAsync(Chunk("first", [1f, 0f, 0f]));
        await store.UpsertAsync(Chunk("second", [0f, 1f, 0f]));

        var results = await store.SearchAsync(new float[] { 1f, 0f, 0f }, 1);

        var result = Assert.Single(results);
        Assert.Equal("first", result.Chunk.Id);
    }

    [Fact]
    public async Task UpsertAsync_ReplacesRecordWithSameId()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        await store.InitializeAsync();
        await store.UpsertAsync(Chunk("same-id", [1f, 0f, 0f], "Original"));
        await store.UpsertAsync(Chunk("same-id", [0f, 1f, 0f], "Updated"));

        var results = await store.SearchAsync(new float[] { 0f, 1f, 0f }, 10);

        var result = Assert.Single(results);
        Assert.Equal("Updated", result.Chunk.Text);
        Assert.Equal("same-id", result.Chunk.Id);
    }

    [Fact]
    public async Task DeleteAsync_RemovesRecordFromSearchResults()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        await store.InitializeAsync();
        await store.UpsertAsync(Chunk("remove-me", [1f, 0f, 0f]));

        await store.DeleteAsync("remove-me");

        Assert.Empty(await store.SearchAsync(new float[] { 1f, 0f, 0f }, 10));
    }

    [Fact]
    public async Task UpsertAsync_AllowsMissingOptionalMetadata()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        var chunk = new VectorChunk(
            "without-metadata",
            "source",
            0,
            "Text",
            new float[] { 1f, 0f, 0f });
        await store.UpsertAsync(chunk);

        var result = Assert.Single(await store.SearchAsync(new float[] { 1f, 0f, 0f }, 1));

        Assert.Null(result.Chunk.MetadataJson);
    }

    [Fact]
    public async Task SearchAsync_OnEmptyStoreReturnsNoResults()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);
        await store.InitializeAsync();

        Assert.Empty(await store.SearchAsync(new float[] { 1f, 0f, 0f }, 5));
    }

    [Fact]
    public async Task InitializeAsync_CanBeCalledRepeatedly()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await store.InitializeAsync();
        await store.InitializeAsync();
        await store.UpsertAsync(Chunk("once", [1f, 0f, 0f]));

        var result = Assert.Single(await store.SearchAsync(new float[] { 1f, 0f, 0f }, 1));
        Assert.Equal("once", result.Chunk.Id);
    }

    [Fact]
    public async Task Data_PersistsWhenStoreIsReopened()
    {
        await using var database = new TemporaryDatabase();
        var firstStore = CreateStore(database);
        await firstStore.InitializeAsync();
        await firstStore.UpsertAsync(Chunk("persistent", [1f, 0f, 0f], "Persisted text"));

        var reopenedStore = CreateStore(database);
        var result = Assert.Single(
            await reopenedStore.SearchAsync(new float[] { 1f, 0f, 0f }, 1));

        Assert.Equal("persistent", result.Chunk.Id);
        Assert.Equal("Persisted text", result.Chunk.Text);
        Assert.Equal("source", result.Chunk.SourceId);
        Assert.Equal(2, result.Chunk.ChunkIndex);
        Assert.Equal("{\"kind\":\"note\"}", result.Chunk.MetadataJson);
    }

    [Fact]
    public async Task DependencyInjection_RegistersTheSqliteImplementationAsASingleton()
    {
        await using var database = new TemporaryDatabase();
        var services = new ServiceCollection();
        services.AddSqliteChunkVectorStore(database.ConnectionString, vectorDimensions: 3);

        using var provider = services.BuildServiceProvider();
        var first = provider.GetRequiredService<IChunkVectorStore>();
        var second = provider.GetRequiredService<IChunkVectorStore>();

        Assert.Same(first, second);
        await first.InitializeAsync();
    }

    [Fact]
    public async Task SearchAsync_RejectsNonPositiveLimit()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => store.SearchAsync(new float[] { 1f, 0f, 0f }, 0));
    }

    [Fact]
    public async Task UpsertAsync_RejectsEmbeddingWithWrongDimension()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await Assert.ThrowsAsync<ArgumentException>(
            () => store.UpsertAsync(Chunk("invalid", [1f, 0f])));
    }

    [Fact]
    public async Task SearchAsync_RejectsEmbeddingWithWrongDimension()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await Assert.ThrowsAsync<ArgumentException>(
            () => store.SearchAsync(new float[] { 1f, 0f }, 1));
    }

    [Fact]
    public async Task UpsertAsync_RejectsNonFiniteEmbeddingValues()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await Assert.ThrowsAsync<ArgumentException>(
            () => store.UpsertAsync(Chunk("invalid", [1f, float.NaN, 0f])));
    }

    [Fact]
    public async Task Operations_RejectZeroVectorsForCosineDistance()
    {
        await using var database = new TemporaryDatabase();
        var store = CreateStore(database);

        await Assert.ThrowsAsync<ArgumentException>(
            () => store.UpsertAsync(Chunk("invalid", [0f, 0f, 0f])));
        await Assert.ThrowsAsync<ArgumentException>(
            () => store.SearchAsync(new float[] { 0f, 0f, 0f }, 1));
    }

    private static SqliteChunkVectorStore CreateStore(TemporaryDatabase database)
        => database.CreateStore();

    private static VectorChunk Chunk(
        string id,
        float[] embedding,
        string text = "Chunk text")
        => new(id, "source", 2, text, embedding, "{\"kind\":\"note\"}");

    private sealed class TemporaryDatabase : IAsyncDisposable
    {
        private readonly string directory;
        private readonly List<SqliteChunkVectorStore> stores = [];

        public TemporaryDatabase()
        {
            directory = Path.Combine(
                Path.GetTempPath(),
                "SozinComet.VectorStore.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        public SqliteChunkVectorStore CreateStore()
        {
            var store = new SqliteChunkVectorStore(ConnectionString, vectorDimensions: 3);
            stores.Add(store);
            return store;
        }

        public string ConnectionString
            => $"Data Source={Path.Combine(directory, "vectors.db")};Pooling=False";

        public ValueTask DisposeAsync()
        {
            foreach (var store in stores)
            {
                store.Dispose();
            }

            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }

            return ValueTask.CompletedTask;
        }
    }
}
