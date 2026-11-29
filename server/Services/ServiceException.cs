namespace PdfAiAssistant.Api.Services;

public sealed class ServiceException : Exception
{
    public ServiceException(int statusCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
