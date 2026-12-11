namespace Prawnwire;

/// <summary>
/// The one error the client raises for a failed call: a refusal by the API, a network failure, a timeout or a missing
/// API key. A cancelled <see cref="CancellationToken"/> raises <see cref="OperationCanceledException"/> instead.
/// </summary>
public sealed class PrawnwireException : Exception
{
    /// <summary>Creates an error. The client does this itself; the constructor is public for your own tests.</summary>
    /// <param name="status">The HTTP status, or 0 when there was no response.</param>
    /// <param name="code">An <see cref="int"/> or a <see cref="string"/>. See <see cref="Code"/>.</param>
    /// <param name="message">A human readable message.</param>
    /// <param name="retryAfter">Seconds to wait, on a 429.</param>
    /// <param name="innerException">The cause of a network failure or timeout.</param>
    public PrawnwireException(int status, object code, string message, int? retryAfter = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Status = status;
        Code = code;
        RetryAfter = retryAfter;
    }

    /// <summary>The HTTP status, or 0 when no response arrived or the request never left.</summary>
    public int Status { get; }

    /// <summary>
    /// The API's code, or one of the client's own. Either an <see cref="int"/> (the send API's <c>ErrorCode</c>, such as
    /// 300 or 406) or a <see cref="string"/> (such as <c>"not_found"</c>, <c>"daily_cap"</c>, <c>"timeout"</c>,
    /// <c>"network_error"</c>, <c>"invalid_response"</c>, <c>"http_error"</c> or <c>"missing_api_key"</c>), so match
    /// it with a pattern: <c>ex.Code is 406</c>, <c>ex.Code is "paused"</c>.
    /// </summary>
    public object Code { get; }

    /// <summary>
    /// Seconds to wait before trying again, from the <c>Retry-After</c> header of a 429; otherwise
    /// <see langword="null"/>. The client never retries or sleeps by itself.
    /// </summary>
    public int? RetryAfter { get; }
}
