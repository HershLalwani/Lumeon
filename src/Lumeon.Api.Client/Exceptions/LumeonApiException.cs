namespace Lumeon.Api.Client.Exceptions;

/// <summary>
/// Exception thrown when API communication fails
/// </summary>
public class LumeonApiException : Exception
{
    public int? StatusCode { get; }
    public string? ResponseBody { get; }

    public LumeonApiException(string message) : base(message)
    {
    }

    public LumeonApiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public LumeonApiException(string message, int statusCode, string? responseBody = null)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }
}
