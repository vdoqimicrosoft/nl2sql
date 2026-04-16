using Microsoft.Extensions.DependencyInjection;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Extension methods for registering RAG infrastructure services with a <see cref="IServiceCollection"/>.
/// </summary>
public static class RagServiceExtensions
{
    /// <summary>
    /// Registers all RAG infrastructure services with the service collection.
    /// All implementations are registered as singletons.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="vectorSize">Optional vector size for the TF-IDF embedding service. Defaults to 512.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddRagServices(this IServiceCollection services, int vectorSize = 512)
    {
        // Text embedding service - TF-IDF based, singleton to preserve vocabulary
        services.AddSingleton<ITextEmbeddingService>(new TextEmbeddingService(vectorSize));

        // Vector store - in-memory implementation
        services.AddSingleton<IVectorStore>(sp =>
        {
            var embedding = sp.GetRequiredService<ITextEmbeddingService>();
            return new InMemoryVectorStore(embedding);
        });

        // Training data repository - in-memory implementation
        services.AddSingleton<ITrainingDataRepository>(sp =>
        {
            var vectorStore = sp.GetRequiredService<IVectorStore>();
            return new InMemoryTrainingDataRepository(vectorStore);
        });

        return services;
    }

    /// <summary>
    /// Registers all RAG infrastructure services with a custom embedding service.
    /// Use this overload when integrating an external embedding API.
    /// </summary>
    /// <typeparam name="TEmbedding">The concrete type of the embedding service to use.</typeparam>
    /// <param name="services">The service collection to add services to.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddRagServices<TEmbedding>(this IServiceCollection services)
        where TEmbedding : class, ITextEmbeddingService
    {
        services.AddSingleton<ITextEmbeddingService, TEmbedding>();

        services.AddSingleton<IVectorStore>(sp =>
        {
            var embedding = sp.GetRequiredService<ITextEmbeddingService>();
            return new InMemoryVectorStore(embedding);
        });

        services.AddSingleton<ITrainingDataRepository>(sp =>
        {
            var vectorStore = sp.GetRequiredService<IVectorStore>();
            return new InMemoryTrainingDataRepository(vectorStore);
        });

        return services;
    }
}
