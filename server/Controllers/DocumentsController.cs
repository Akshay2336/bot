using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using PdfAiAssistant.Api.Models;
using PdfAiAssistant.Api.Services;

namespace PdfAiAssistant.Api.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController : ControllerBase
{
    private readonly DocumentService _documents;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        DocumentService documents,
        ILogger<DocumentsController> logger)
    {
        _documents = documents;
        _logger = logger;
    }

    [HttpPost]
    [RequestSizeLimit(21L * 1024 * 1024)]
    public async Task<ActionResult<UploadDocumentResponse>> Upload(
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _documents.UploadAsync(file, cancellationToken));
        }
        catch (ServiceException exception)
        {
            return Problem(
                statusCode: exception.StatusCode,
                title: "PDF upload could not be completed",
                detail: exception.Message);
        }
        catch (MongoException exception)
        {
            _logger.LogError(exception, "MongoDB failed while storing uploaded PDF chunks");
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Document storage is unavailable",
                detail: "Check the MongoDB connection and confirm the Atlas Vector Search index is configured.");
        }
    }
}
