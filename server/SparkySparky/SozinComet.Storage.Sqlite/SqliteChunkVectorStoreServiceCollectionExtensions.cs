using Microsoft.Extensions.DependencyInjection;
using SozinComet.Services;

namespace SozinComet.Storage.Sqlite;

public static class SqliteChunkVectorStoreServiceCollectionExtensions
{
    public static IServiceCollection AddSqliteChunkVectorStore(
        this IServiceCollection services,
        string connectionString,
        int vectorDimensions,
        string collectionName = "document_chunks")
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vectorDimensions);

        services.AddSingleton<IChunkVectorStore>(
            _ => new SqliteChunkVectorStore(
                connectionString,
                vectorDimensions,
                collectionName));

        return services;
    }
}
