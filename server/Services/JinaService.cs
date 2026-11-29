using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PdfAiAssistant.Api.Models;

namespace PdfAiAssistant.Api.Services;

public sealed class JinaService
{
    public const int EmbeddingBatchSize = 200;
    public const int EmbeddingDimensions = 768;

    private const int MaxRateLimitRetries = 4;
    private const string ApiUrl = "https://api.jina.ai/v1/embeddings";

    private readonly HttpClient _httpClient;
    private readonly JinaOptions _options;
    private readonly ILogger<JinaService> _logger;

    public JinaService(
        HttpClient httpClient,
        IOptions<JinaOptions> options,
        ILogger<JinaService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<IReadOnlyList<double>>> EmbedDocumentsAsync(
        IReadOnlyList<TextChunk> chunks,
        CancellationToken cancellationToken)
    {
        EnsureConfigured();
        if (chunks.Count == 0)
        {
            return Array.Empty<IReadOnlyList<double>>();
        }

        var embeddings = new List<IReadOnlyList<double>>(chunks.Count);
        for (var offset = 0; offset < chunks.Count; offset += EmbeddingBatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var batch = chunks.Skip(offset).Take(EmbeddingBatchSize).ToArray();
            if (batch.Any(chunk => string.IsNullOrWhiteSpace(chunk.Text)))
            {
                throw new ServiceException(
                    StatusCodes.Status400BadRequest,
                    "Document chunks cannot be empty when generating embeddings.");
            }

            embeddings.AddRange(await EmbedAsync(
                batch.Select(chunk => chunk.Text).ToArray(),
                cancellationToken));
        }

        return embeddings;
    }

    public async Task<IReadOnlyList<double>> EmbedQuestionAsync(
        string question,
        CancellationToken cancellationToken)
    {
        EnsureConfigured();
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ServiceException(
                StatusCodes.Status400BadRequest,
                "The question cannot be empty.");
        }

        var embeddings = await EmbedAsync(
            new[] { question },
            cancellationToken);
        return embeddings[0];
    }

    private async Task<IReadOnlyList<IReadOnlyList<double>>> EmbedAsync(
        IReadOnlyList<string> input,
        CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Serialize(new
        {
            model = _options.EmbeddingModel,
            input
        });

        for (var attempt = 0; attempt <= MaxRateLimitRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var request = new HttpRequestMessage(HttpMethod.Post, ApiUrl);
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                _logger.LogError(exception, "Jina embedding request failed to connect");
                throw new ServiceException(
                    StatusCodes.Status502BadGateway,
                    "Could not connect to Jina AI. Check the server's internet connection.",
                    exception);
            }
            catch (TaskCanceledException exception)
                when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Jina embedding request timed out");
                throw new ServiceException(
                    StatusCodes.Status504GatewayTimeout,
                    "Jina AI took too long to respond. Please try again.",
                    exception);
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        await using var stream =
                            await response.Content.ReadAsStreamAsync(cancellationToken);
                        using var document = await JsonDocument.ParseAsync(
                            stream,
                            cancellationToken: cancellationToken);
                        return ReadEmbeddings(document.RootElement, input.Count);
                    }
                    catch (JsonException exception)
                    {
                        _logger.LogError(exception, "Jina returned invalid embedding JSON");
                        throw new ServiceException(
                            StatusCodes.Status502BadGateway,
                            "Jina AI returned an unreadable embedding response.",
                            exception);
                    }
                }

                if (response.StatusCode == HttpStatusCode.TooManyRequests &&
                    attempt < MaxRateLimitRetries)
                {
                    var delay = GetRetryDelay(response, attempt);
                    _logger.LogWarning(
                        "Jina rate limit reached; retrying in {DelaySeconds} seconds (attempt {Attempt}/{MaxRetries})",
                        delay.TotalSeconds,
                        attempt + 1,
                        MaxRateLimitRetries);
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                _logger.LogError(
                    "Jina embeddings failed with status {StatusCode}",
                    (int)response.StatusCode);
                throw new ServiceException(
                    response.StatusCode == HttpStatusCode.TooManyRequests
                        ? StatusCodes.Status429TooManyRequests
                        : StatusCodes.Status502BadGateway,
                    GetFailureMessage(response.StatusCode));
            }
        }

        throw new ServiceException(
            StatusCodes.Status502BadGateway,
            "Jina embedding request failed after multiple rate-limit retries.");
    }

    private static IReadOnlyList<IReadOnlyList<double>> ReadEmbeddings(
        JsonElement response,
        int expectedCount)
    {
        if (response.ValueKind != JsonValueKind.Object ||
            !response.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() != expectedCount)
        {
            throw new ServiceException(
                StatusCodes.Status502BadGateway,
                "Jina returned an incomplete embedding response.");
        }

        var ordered = new IReadOnlyList<double>?[expectedCount];
        foreach (var item in data.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object ||
                !item.TryGetProperty("index", out var indexElement) ||
                !indexElement.TryGetInt32(out var index) ||
                index < 0 ||
                index >= expectedCount ||
                ordered[index] is not null ||
                !item.TryGetProperty("embedding", out var embedding) ||
                embedding.ValueKind != JsonValueKind.Array ||
                embedding.GetArrayLength() != EmbeddingDimensions)
            {
                throw new ServiceException(
                    StatusCodes.Status502BadGateway,
                    "Jina returned an invalid embedding response.");
            }

            var vector = new double[EmbeddingDimensions];
            var position = 0;
            foreach (var value in embedding.EnumerateArray())
            {
                if (value.ValueKind != JsonValueKind.Number ||
                    !value.TryGetDouble(out vector[position]))
                {
                    throw new ServiceException(
                        StatusCodes.Status502BadGateway,
                        "Jina returned an invalid embedding vector.");
                }

                position++;
            }

            ordered[index] = vector;
        }

        if (ordered.Any(embedding => embedding is null))
        {
            throw new ServiceException(
                StatusCodes.Status502BadGateway,
                "Jina did not return embeddings for every input.");
        }

        return ordered.Select(embedding => embedding!).ToArray();
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new ServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "Jina AI is not configured. Set Jina:ApiKey in server user-secrets.");
        }

        if (!string.Equals(
                _options.EmbeddingModel,
                "jina-embeddings-v2-base-en",
                StringComparison.Ordinal) ||
            _options.EmbeddingDimensions != EmbeddingDimensions)
        {
            throw new ServiceException(
                StatusCodes.Status503ServiceUnavailable,
                "Jina must use jina-embeddings-v2-base-en with 768 embedding dimensions.");
        }
    }

    private static TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        var retryAfter = response.Headers.RetryAfter;
        if (retryAfter?.Delta is TimeSpan delta)
        {
            return delta < TimeSpan.Zero ? TimeSpan.Zero : delta;
        }

        if (retryAfter?.Date is DateTimeOffset date)
        {
            var delay = date - DateTimeOffset.UtcNow;
            return delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
        }

        return TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, attempt + 1)));
    }

    private static string GetFailureMessage(HttpStatusCode statusCode)
    {
        if (statusCode == HttpStatusCode.Unauthorized ||
            statusCode == HttpStatusCode.Forbidden)
        {
            return "Jina AI rejected the API key or the key does not have permission to create embeddings.";
        }

        if (statusCode == HttpStatusCode.TooManyRequests)
        {
            return "Jina AI rate limits or usage limits were exceeded. Check the Jina API account and try again later.";
        }

        if (statusCode == HttpStatusCode.BadRequest)
        {
            return "Jina AI rejected the embedding request. Check the model, dimensions, and input.";
        }

        if ((int)statusCode >= 500)
        {
            return "Jina AI is temporarily unavailable. Please try again later.";
        }

        return "Jina AI could not create embeddings. Check its API key and account limits.";
    }
}
