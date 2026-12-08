# SozinComet SQLite vector storage

This project adapts SQLite `sqlite-vec` to SozinComet's provider-neutral `IChunkVectorStore` contract. The AI and RAG code depends on the contract in `SozinComet`; SQLite-specific types and packages remain isolated here.

Register the local store in the application host:

```csharp
services.AddSqliteChunkVectorStore(
    "Data Source=sozincomet-vectors.db",
    vectorDimensions: 768);
```

Set `vectorDimensions` to the output size of the chosen embedding model. The same embedding model and dimensions must be used for stored chunks and search queries. Generate embeddings in the calling application (for example through `Microsoft.Extensions.AI`); this project only persists and searches vectors.

The SQLite connector is a prerelease package, so its version is pinned in the project file. Keep all projects targeting .NET 8.0 and run the storage tests on each deployment platform to verify the native SQLite extension is available there.
