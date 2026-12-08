using SozinComet.Models;

namespace SozinComet.Services;

public interface IChunkVectorStore
{
    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task UpsertAsync(VectorChunk chunk, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VectorChunkSearchResult>> SearchAsync(
        ReadOnlyMemory<float> embedding,
        int limit,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string chunkId, CancellationToken cancellationToken = default);
}

public sealed record VectorChunkSearchResult(VectorChunk Chunk, double? Similarity);
