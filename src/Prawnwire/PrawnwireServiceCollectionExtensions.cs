using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Prawnwire;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers <see cref="PrawnwireClient"/> with dependency injection.</summary>
public static class PrawnwireServiceCollectionExtensions
{
    /// <summary>The name of the <see cref="IHttpClientFactory"/> client.</summary>
    private const string HttpClientName = "Prawnwire";

    /// <summary>
    /// Registers <see cref="PrawnwireClient"/> on top of <see cref="IHttpClientFactory"/>. Do not add a handler that
    /// retries: the API has no idempotency key, so a retried send can deliver twice.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="apiKey">The API key. When null, <c>PRAWNWIRE_API_KEY</c> is read.</param>
    /// <returns>The HTTP client builder, for proxies and your own handlers.</returns>
    public static IHttpClientBuilder AddPrawnwire(this IServiceCollection services, string? apiKey = null) =>
        services.AddPrawnwire(options => options.ApiKey = apiKey);

    /// <inheritdoc cref="AddPrawnwire(IServiceCollection, string)" />
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Sets the key, base URL and timeout.</param>
    public static IHttpClientBuilder AddPrawnwire(this IServiceCollection services, Action<PrawnwireClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddOptions<PrawnwireClientOptions>().Configure(configure);

        return services
            // The client applies its own timeout, which HttpClient's 100 second default must not cut short.
            .AddHttpClient(HttpClientName, http => http.Timeout = Timeout.InfiniteTimeSpan)
            // The factory logs headers at Trace level; the key must not be one of them.
            .RedactLoggedHeaders(["Authorization"])
            .AddTypedClient((http, provider) =>
                new PrawnwireClient(provider.GetRequiredService<IOptions<PrawnwireClientOptions>>().Value, http));
    }
}
