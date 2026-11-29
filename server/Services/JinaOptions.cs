namespace PdfAiAssistant.Api.Services;

public sealed class JinaOptions
{
    public string ApiKey { get; set; } = "";
    public string EmbeddingModel { get; set; } = "jina-embeddings-v2-base-en";
    public int EmbeddingDimensions { get; set; } = 768;
}
