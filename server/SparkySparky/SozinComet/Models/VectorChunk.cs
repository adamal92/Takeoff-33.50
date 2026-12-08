namespace SozinComet.Models;

public sealed record VectorChunk(
    string Id,
    string SourceId,
    int ChunkIndex,
    string Text,
    ReadOnlyMemory<float> Embedding,
    string? MetadataJson = null);
