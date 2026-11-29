using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace PdfAiAssistant.Api.Models;

public sealed class DocumentChunk
{
    [BsonId]
    public ObjectId Id { get; set; } = ObjectId.GenerateNewId();

    [BsonElement("documentId")]
    public string DocumentId { get; set; } = "";

    [BsonElement("fileName")]
    public string FileName { get; set; } = "";

    [BsonElement("pageNumber")]
    public int PageNumber { get; set; }

    [BsonElement("chunkIndex")]
    public int ChunkIndex { get; set; }

    [BsonElement("text")]
    public string Text { get; set; } = "";

    [BsonElement("embedding")]
    public List<double> Embedding { get; set; } = [];
}

public sealed class RetrievedChunk
{
    [BsonElement("documentId")]
    public string DocumentId { get; set; } = "";

    [BsonElement("pageNumber")]
    public int PageNumber { get; set; }

    [BsonElement("chunkIndex")]
    public int ChunkIndex { get; set; }

    [BsonElement("text")]
    public string Text { get; set; } = "";

    [BsonElement("score")]
    public double Score { get; set; }
}
