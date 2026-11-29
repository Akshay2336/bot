namespace PdfAiAssistant.Api.Models;

public sealed record UploadDocumentResponse(
    string DocumentId,
    string FileName,
    int PageCount,
    int ChunkCount);

public sealed record ChatRequest(string DocumentId, string Question);

public sealed record ChatSource(int Page);

public sealed record ChatResponse(string Answer, IReadOnlyList<ChatSource> Sources);

public sealed record TextChunk(int PageNumber, int ChunkIndex, string Text);
