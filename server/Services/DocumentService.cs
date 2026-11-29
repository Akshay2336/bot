
using System.Diagnostics;
using System.Text;
using MongoDB.Driver;
using PdfAiAssistant.Api.Models;
using UglyToad.PdfPig;

namespace PdfAiAssistant.Api.Services;

public sealed class DocumentService
{
    private const int MaxFileSizeBytes = 20 * 1024 * 1024;

    // Each chunk contains approximately 1,800 characters.
    private const int ChunkSizeCharacters = 1800;

    // Keep 200 characters from the previous chunk for context.
    private const int ChunkOverlapCharacters = 200;

    private const int MaxChunksPerDocument = 5000;

    // Uses the batch size configured in JinaService (currently 500).
    private const int EmbeddingBatchSize = JinaService.EmbeddingBatchSize;

    private readonly JinaService _jina;
    private readonly MongoChunkStore _store;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        JinaService jina,
        MongoChunkStore store,
        ILogger<DocumentService> logger)
    {
        _jina = jina;
        _store = store;
        _logger = logger;
    }

    public async Task<UploadDocumentResponse> UploadAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        // Measure total document processing time.
        var totalStopwatch = Stopwatch.StartNew();

        // Validate uploaded file.
        if (file is null || file.Length == 0)
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "Choose a non-empty PDF file.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new ServiceException(
                StatusCodes.Status413PayloadTooLarge,
                "The PDF must be 20 MB or smaller.");
        }

        if (!Path.GetExtension(file.FileName)
            .Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "Only PDF files can be uploaded.");
        }

        // Read the complete uploaded PDF into memory.
        await using var uploadedFile =
            new MemoryStream((int)file.Length);

        await file.CopyToAsync(uploadedFile, cancellationToken);

        var fileBytes = uploadedFile.ToArray();

        if (!ContainsPdfHeader(fileBytes))
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "The uploaded file does not appear to be a valid PDF.");
        }

        // Measure PDF text extraction time.
        var extractionStopwatch = Stopwatch.StartNew();

        List<(int PageNumber, string Text)> pages;

        try
        {
            using var stream = new MemoryStream(
                fileBytes,
                writable: false);

            using var pdf = PdfDocument.Open(stream);

            pages = pdf.GetPages()
                .Select(page => (page.Number, page.Text))
                .ToList();
        }
        catch (Exception exception) when (
            exception is not OutOfMemoryException
            and not OperationCanceledException)
        {
            _logger.LogWarning(
                exception,
                "Could not extract text from uploaded PDF {FileName}",
                file.FileName);

            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "The PDF could not be read. Check that it is not damaged or password-protected.",
                exception);
        }

        extractionStopwatch.Stop();

        _logger.LogInformation(
            "PDF extraction took {ElapsedMilliseconds} ms for {PageCount} pages",
            extractionStopwatch.ElapsedMilliseconds,
            pages.Count);

        // Measure text chunking time.
        var chunkingStopwatch = Stopwatch.StartNew();

        var textChunks = pages
            .SelectMany(page => SplitPage(page.PageNumber, page.Text))
            .ToArray();

        chunkingStopwatch.Stop();

        _logger.LogInformation(
            "Text chunking took {ElapsedMilliseconds} ms. Generated {ChunkCount} chunks",
            chunkingStopwatch.ElapsedMilliseconds,
            textChunks.Length);

        if (textChunks.Length == 0)
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "No selectable text was found in the PDF. Scanned PDFs need OCR before they can be used.");
        }

        if (textChunks.Length > MaxChunksPerDocument)
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                $"The PDF created {textChunks.Length:N0} text chunks, which exceeds the {MaxChunksPerDocument:N0}-chunk processing limit. Try splitting it into smaller parts.");
        }

        // Verify MongoDB configuration.
        _store.EnsureConfigured();

        // Generate one ID for all chunks belonging to this PDF.
        var documentId = Guid.NewGuid().ToString("N");

        var fileName = Path.GetFileName(file.FileName);

        // Display the configured batch size for debugging.
        _logger.LogInformation(
            "Configured embedding batch size: {BatchSize}",
            EmbeddingBatchSize);

        // Process embeddings and save each batch separately.
        for (int offset = 0;
             offset < textChunks.Length;
             offset += EmbeddingBatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Get the next batch of text chunks.
            var batch = textChunks
                .Skip(offset)
                .Take(EmbeddingBatchSize)
                .ToArray();

            // Display the actual number of chunks in this batch.
            _logger.LogInformation(
                "Actual batch size: {BatchSize}",
                batch.Length);

            _logger.LogInformation(
                "Generating embeddings for chunks {Start}-{End} of {Total} in document {DocumentId}",
                offset + 1,
                offset + batch.Length,
                textChunks.Length,
                documentId);

            // Measure Jina embedding generation time.
            var jinaStopwatch = Stopwatch.StartNew();

            IReadOnlyList<IReadOnlyList<double>> embeddings;

            try
            {
                embeddings = await _jina.EmbedDocumentsAsync(
                    batch,
                    cancellationToken);
            }
            catch (ServiceException exception)
            {
                _logger.LogError(
                    exception,
                    "Jina embedding failed for batch starting at chunk {StartChunk} of document {DocumentId}",
                    offset + 1,
                    documentId);

                throw;
            }
            finally
            {
                jinaStopwatch.Stop();

                _logger.LogInformation(
                    "Jina embedding took {ElapsedMilliseconds} ms for {ChunkCount} chunks",
                    jinaStopwatch.ElapsedMilliseconds,
                    batch.Length);
            }

            // Verify that every chunk received an embedding.
            if (embeddings.Count != batch.Length)
            {
                throw new ServiceException(
                    StatusCodes.Status502BadGateway,
                    $"Jina generated incomplete embeddings for the batch starting at chunk {offset + 1}.");
            }

            // Convert the current batch into MongoDB documents.
            var chunksToSave = batch
                .Select((chunk, index) => new DocumentChunk
                {
                    DocumentId = documentId,
                    FileName = fileName,
                    PageNumber = chunk.PageNumber,
                    ChunkIndex = chunk.ChunkIndex,
                    Text = chunk.Text,
                    Embedding = embeddings[index].ToList()
                })
                .ToArray();

            // Measure MongoDB insertion time.
            var mongoStopwatch = Stopwatch.StartNew();

            try
            {
                await _store.InsertAsync(
                    chunksToSave,
                    cancellationToken);
            }
            catch (MongoException exception)
            {
                _logger.LogError(
                    exception,
                    "MongoDB failed while saving batch starting at chunk {StartChunk} of document {DocumentId}",
                    offset + 1,
                    documentId);

                throw;
            }
            finally
            {
                mongoStopwatch.Stop();

                _logger.LogInformation(
                    "MongoDB insertion took {ElapsedMilliseconds} ms for {ChunkCount} chunks",
                    mongoStopwatch.ElapsedMilliseconds,
                    chunksToSave.Length);
            }

            _logger.LogInformation(
                "Saved {Saved} chunks out of {Total} for document {DocumentId}",
                offset + batch.Length,
                textChunks.Length,
                documentId);
        }

        // Measure total document processing time.
        totalStopwatch.Stop();

        _logger.LogInformation(
            "Successfully processed document {DocumentId}. Total time: {ElapsedMilliseconds} ms. Pages: {PageCount}. Chunks: {ChunkCount}",
            documentId,
            totalStopwatch.ElapsedMilliseconds,
            pages.Count,
            textChunks.Length);

        return new UploadDocumentResponse(
            documentId,
            fileName,
            pages.Count,
            textChunks.Length);
    }

    // Split page text into smaller overlapping chunks.
    private IEnumerable<TextChunk> SplitPage(
        int pageNumber,
        string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            yield break;
        }

        var trimmedText = text.Trim();

        var chunkIndex = 0;
        var start = 0;

        while (start < trimmedText.Length)
        {
            var end = Math.Min(
                start + ChunkSizeCharacters,
                trimmedText.Length);

            // Try to split at a word boundary.
            if (end < trimmedText.Length)
            {
                var boundary = trimmedText.LastIndexOfAny(
                    new[] { ' ', '\t', '\r', '\n' },
                    end - 1,
                    end - start);

                if (boundary > start + ChunkSizeCharacters / 2)
                {
                    end = boundary;
                }
            }

            var chunkText = trimmedText[start..end].Trim();

            if (!string.IsNullOrWhiteSpace(chunkText))
            {
                yield return new TextChunk(
                    pageNumber,
                    chunkIndex++,
                    chunkText);
            }

            if (end >= trimmedText.Length)
            {
                yield break;
            }

            // Maintain 200 characters of overlap.
            start = Math.Max(
                end - ChunkOverlapCharacters,
                start + 1);
        }
    }

    // Check whether the uploaded file contains a PDF header.
    private static bool ContainsPdfHeader(byte[] bytes)
    {
        var headerLength = Math.Min(bytes.Length, 1024);

        return Encoding.ASCII
            .GetString(bytes, 0, headerLength)
            .Contains("%PDF-", StringComparison.Ordinal);
    }
}
