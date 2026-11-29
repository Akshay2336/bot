using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using PdfAiAssistant.Api.Models;
using PdfAiAssistant.Api.Services;

namespace PdfAiAssistant.Api.Controllers;

[ApiController]
[Route("api/chat")]
public sealed class ChatController : ControllerBase
{
    private readonly ChatService _chat;
    private readonly ILogger<ChatController> _logger;

    public ChatController(ChatService chat, ILogger<ChatController> logger)
    {
        _chat = chat;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<ChatResponse>> Ask(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _chat.AskAsync(request, cancellationToken));
        }
        catch (ServiceException exception)
        {
            return Problem(
                statusCode: exception.StatusCode,
                title: "The question could not be answered",
                detail: exception.Message);
        }
        catch (MongoException exception)
        {
            _logger.LogError(exception, "MongoDB failed while retrieving PDF chunks");
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Document search is unavailable",
                detail: "Check the MongoDB connection and confirm the Atlas Vector Search index is configured.");
        }
    }
}
