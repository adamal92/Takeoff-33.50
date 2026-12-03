using CommunityToolkit.VectorData.SqliteVec;
using Microsoft.Extensions.VectorData;
using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Storage.Sqlite;

public sealed class SqliteChunkVectorStore : IChunkVectorStore, IDisposable
{
    private readonly SqliteDynamicCollection collection;
    private readonly int vectorDimensions;
    private readonly SemaphoreSlim initializationLock = new(1, 1);
    private bool initialized;
    private bool disposed;

    public SqliteChunkVectorStore(
        string connectionString,
        int vectorDimensions,
        string collectionName = "document_chunks")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vectorDimensions);

        this.vectorDimensions = vectorDimensions;

        var vectorStore = new SqliteVectorStore(connectionString);
        collection = vectorStore.GetDynamicCollection(
            collectionName,
            new VectorStoreCollectionDefinition
            {
                Properties =
                [
                    new VectorStoreKeyProperty("Id", typeof(string)),
                    new VectorStoreDataProperty("SourceId", typeof(string)),
                    new VectorStoreDataProperty("ChunkIndex", typeof(int)),
                    new VectorStoreDataProperty("Text", typeof(string)),
                    new VectorStoreDataProperty("MetadataJson", typeof(string)),
                    new VectorStoreVectorProperty(
                        "Embedding",
                        typeof(ReadOnlyMemory<float>),
                        vectorDimensions)
                    {
                        DistanceFunction = DistanceFunction.CosineDistance
                    }
                ]
            });
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (initialized)
        {
            return;
        }

        await initializationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!initialized)
            {
                await collection.EnsureCollectionExistsAsync(cancellationToken)
                    .ConfigureAwait(false);
                initialized = true;
            }
        }
        finally
        {
            initializationLock.Release();
        }
    }

    public async Task UpsertAsync(
        VectorChunk chunk,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        ArgumentException.ThrowIfNullOrWhiteSpace(chunk.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(chunk.SourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(chunk.Text);
        ArgumentOutOfRangeException.ThrowIfNegative(chunk.ChunkIndex);
        ValidateEmbedding(chunk.Embedding);

        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        await collection.UpsertAsync(
            new Dictionary<string, object?>
            {
                ["Id"] = chunk.Id,
                ["SourceId"] = chunk.SourceId,
                ["ChunkIndex"] = chunk.ChunkIndex,
                ["Text"] = chunk.Text,
                ["MetadataJson"] = chunk.MetadataJson,
                ["Embedding"] = chunk.Embedding
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<VectorChunkSearchResult>> SearchAsync(
        ReadOnlyMemory<float> embedding,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        ValidateEmbedding(embedding);

        await InitializeAsync(cancellationToken).ConfigureAwait(false);

        var results = new List<VectorChunkSearchResult>();
        await foreach (var result in collection.SearchAsync(
                embedding,
                limit,
                new VectorSearchOptions<Dictionary<string, object?>> { IncludeVectors = true },
                cancellationToken).ConfigureAwait(false))
        {
            double? similarity = result.Score is double cosineDistance
                ? 1d - cosineDistance
                : null;
            results.Add(new VectorChunkSearchResult(MapChunk(result.Record), similarity));
        }

        return results;
    }

    public async Task DeleteAsync(
        string chunkId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chunkId);

        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        await collection.DeleteAsync(chunkId, cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        collection.Dispose();
        initializationLock.Dispose();
    }

    private void ValidateEmbedding(ReadOnlyMemory<float> embedding)
    {
        if (embedding.Length != vectorDimensions)
        {
            throw new ArgumentException(
                $"Expected an embedding with {vectorDimensions} dimensions, but received {embedding.Length}.",
                nameof(embedding));
        }

        var hasNonZeroValue = false;
        foreach (var value in embedding.Span)
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentException(
                    "Embedding values must be finite numbers.",
                    nameof(embedding));
            }

            hasNonZeroValue |= value != 0;
        }

        if (!hasNonZeroValue)
        {
            throw new ArgumentException(
                "A cosine-similarity embedding must contain at least one non-zero value.",
                nameof(embedding));
        }
    }

    private static VectorChunk MapChunk(Dictionary<string, object?> record)
        => new(
            (string)record["Id"]!,
            (string)record["SourceId"]!,
            (int)record["ChunkIndex"]!,
            (string)record["Text"]!,
            (ReadOnlyMemory<float>)record["Embedding"]!,
            (string?)record["MetadataJson"]);
}
