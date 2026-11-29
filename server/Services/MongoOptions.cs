namespace PdfAiAssistant.Api.Services;

public sealed class MongoOptions
{
    public string ConnectionString { get; set; } = "";
    public string DatabaseName { get; set; } = "PdfAiAssistant";
    public string ChunksCollectionName { get; set; } = "DocumentChunks";
    public string VectorIndexName { get; set; } = "document_chunks_vector_index";
}
