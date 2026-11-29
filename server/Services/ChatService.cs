using PdfAiAssistant.Api.Models;

namespace PdfAiAssistant.Api.Services;

public sealed class ChatService
{
    private const int RetrievedChunkCount = 5;
    private readonly JinaService _jina;
    private readonly GeminiService _gemini;
    private readonly MongoChunkStore _store;

    public ChatService(
        JinaService jina,
        GeminiService gemini,
        MongoChunkStore store)
    {
        _jina = jina;
        _gemini = gemini;
        _store = store;
    }

    public async Task<ChatResponse> AskAsync(
        ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DocumentId))
        {
            throw new ServiceException(StatusCodes.Status400BadRequest, "Upload a PDF before asking a question.");
        }

        if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 2000)
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "Enter a question of 1 to 2000 characters.");
        }

        _store.EnsureConfigured();
        var queryVector = await _jina.EmbedQuestionAsync(request.Question, cancellationToken);
        var chunks = await _store.SearchAsync(
            request.DocumentId,
            queryVector,
            RetrievedChunkCount,
            cancellationToken);

        if (chunks.Count == 0)
        {
            return new ChatResponse(
                "I could not find relevant information in the uploaded PDF.",
                Array.Empty<ChatSource>());
        }

        var answer = await _gemini.GenerateAnswerAsync(
            request.Question,
            chunks,
            cancellationToken);
        var sources = chunks
            .Select(chunk => chunk.PageNumber)
            .Distinct()
            .OrderBy(page => page)
            .Select(page => new ChatSource(page))
            .ToArray();

        return new ChatResponse(answer, sources);
    }
}
