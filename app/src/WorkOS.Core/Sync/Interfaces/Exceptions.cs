namespace WorkOS.Core.Sync.Interfaces;

/// <summary>The network is down or the server didn't answer in time. Safe to retry later.</summary>
public class OfflineException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The server answered with an error. Retrying the same request won't help on its own.</summary>
public class ApiException(int statusCode, string message, Exception? inner = null) : Exception(message, inner)
{
    public int StatusCode { get; } = statusCode;
    public bool IsUnauthorized => StatusCode == 401;
}
