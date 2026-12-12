namespace SAMS.Application.Exceptions;

public class AppException : Exception
{
    public int StatusCode { get; }
    public IReadOnlyCollection<string> Errors { get; }

    public AppException(string message, int statusCode = 400, IReadOnlyCollection<string>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors ?? Array.Empty<string>();
    }
}
