namespace Prawnwire;

/// <summary>Settings for a <see cref="PrawnwireClient"/>.</summary>
public sealed class PrawnwireClientOptions
{
    /// <summary>The production API, used when <see cref="BaseUrl"/> is not set.</summary>
    public const string DefaultBaseUrl = "https://api.prawnwire.com/v1";

    /// <summary>
    /// The API key (<c>pw_live_...</c> or <c>pw_test_...</c>). When <see langword="null"/>, the client reads the
    /// <c>PRAWNWIRE_API_KEY</c> environment variable.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>The API base URL, including <c>/v1</c>. Trailing slashes are removed.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// How long one request may take, response body included. Defaults to 30 seconds.
    /// <see cref="TimeSpan.Zero"/> turns the timeout off.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
