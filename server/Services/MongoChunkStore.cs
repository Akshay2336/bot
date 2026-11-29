using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using PdfAiAssistant.Api.Models;

namespace PdfAiAssistant.Api.Services;

public sealed class MongoChunkStore
{
    private readonly MongoOptions _options;
    private readonly Lazy<IMongoCollection<DocumentChunk>> _collection;

    public MongoChunkStore(IOptions<MongoOptions> options)
    {
        _options = options.Value;
        _collection = new Lazy<IMongoCollection<DocumentChunk>>(
            () => CreateCollection(_options.ChunksCollectionName));
    }

    public Task InsertAsync(
        IReadOnlyCollection<DocumentChunk> chunks,
        CancellationToken cancellationToken)
    {
        return Collection.InsertManyAsync(
            chunks,
            cancellationToken: cancellationToken);
    }

    public void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.VectorIndexName))
        {
            throw new ServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "MongoDB Vector Search index name must be configured.");
        }

        _ = Collection;
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        string documentId,
        IReadOnlyList<double> queryVector,
        int resultLimit,
        CancellationToken cancellationToken)
    {
        var vectorSearch = new BsonDocument("$vectorSearch", new BsonDocument
        {
            { "index", _options.VectorIndexName },
            { "path", "embedding" },
            { "queryVector", new BsonArray(queryVector.Select(value => new BsonDouble(value))) },
            { "numCandidates", Math.Max(resultLimit * 20, 100) },
            { "limit", resultLimit },
            { "filter", new BsonDocument("documentId", documentId) }
        });

        var projection = new BsonDocument("$project", new BsonDocument
        {
            { "_id", 0 },
            { "documentId", 1 },
            { "pageNumber", 1 },
            { "chunkIndex", 1 },
            { "text", 1 },
            { "score", new BsonDocument("$meta", "vectorSearchScore") }
        });

        return await Collection
            .Aggregate<RetrievedChunk>(new[] { vectorSearch, projection })
            .ToListAsync(cancellationToken);
    }

    private IMongoCollection<DocumentChunk> Collection => _collection.Value;

    private IMongoCollection<DocumentChunk> CreateCollection(string collectionName)
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new ServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "MongoDB is not configured. Set MongoDB:ConnectionString in server user-secrets.");
        }

        if (string.IsNullOrWhiteSpace(_options.DatabaseName) ||
            string.IsNullOrWhiteSpace(collectionName))
        {
            throw new ServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "MongoDB database and collection settings must be configured.");
        }

        var client = new MongoClient(_options.ConnectionString);
        return client
            .GetDatabase(_options.DatabaseName)
            .GetCollection<DocumentChunk>(collectionName);
    }
}
