using System.Globalization;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Prawnwire;

/// <summary>One request and one answer. Never retries; holds no per-request state.</summary>
internal sealed partial class Transport
{
    // Wire names are snake_case unless a model says otherwise; the send API's PascalCase names are attributes.
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly string UserAgent = "prawnwire-csharp/" +
        typeof(Transport).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    // Shared by every client that is not given an HttpClient, so creating clients never exhausts sockets.
    private static readonly HttpClient SharedHttpClient = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        UseCookies = false,
    })
    { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    private readonly string _apiKey;
    private readonly string _baseUrl;
    private readonly TimeSpan _timeout;
    private readonly HttpClient _http;

    internal Transport(PrawnwireClientOptions options, HttpClient? httpClient)
    {
        var apiKey = (options.ApiKey ?? Environment.GetEnvironmentVariable("PRAWNWIRE_API_KEY"))?.Trim();
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new PrawnwireException(0, "missing_api_key",
                "No API key. Pass one to new PrawnwireClient(apiKey) or set the PRAWNWIRE_API_KEY environment variable.");
        }

        _apiKey = apiKey;
        _baseUrl = options.BaseUrl.TrimEnd('/');
        _timeout = options.Timeout;
        _http = httpClient ?? SharedHttpClient;
    }

    /// <summary>Percent-encodes one path segment: everything but <c>A-Z a-z 0-9 - _ . ~</c>.</summary>
    internal static string Segment(string value, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(value, name);
        return Uri.EscapeDataString(value);
    }

    /// <summary>A query string from the parameters that were set.</summary>
    internal static string Query(params (string Name, object? Value)[] parameters)
    {
        var query = new StringBuilder();
        foreach (var (name, value) in parameters)
        {
            var text = Convert.ToString(value, CultureInfo.InvariantCulture);
            // A date made from a null string has no text either.
            if (value is null || string.IsNullOrEmpty(text) && value is PrawnwireDate)
            {
                continue;
            }

            query.Append(query.Length == 0 ? '?' : '&').Append(name).Append('=').Append(Uri.EscapeDataString(text!));
        }

        return query.ToString();
    }

    internal async Task<T> SendAsync<T>(
        HttpMethod method, string path, object? body, CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        var (response, content) = await ExchangeAsync(method, path, body, "application/json", cancellationToken, headers).ConfigureAwait(false);
        using (response)
        {
            var status = (int)response.StatusCode;
            try
            {
                return JsonSerializer.Deserialize<T>(content, Json) ?? throw InvalidResponse(status, null);
            }
            catch (JsonException exception)
            {
                throw InvalidResponse(status, exception);
            }
        }
    }

    /// <summary>A query string from the members of an object. A member that is null is left out.</summary>
    internal static string Query(System.Text.Json.Nodes.JsonObject? parameters) =>
        parameters is null
            ? ""
            : Query(parameters.Where(entry => entry.Value is not null)
                .Select(entry => (entry.Key, (object?)entry.Value!.ToString().Trim('"'))).ToArray());

    /// <summary>
    /// A call whose body and answer are JSON objects under the API's own names. A body with <c>data</c> and nothing
    /// else comes back as that <c>data</c>. <paramref name="idempotencyHeader"/> names the header that carries the
    /// body's <c>idempotency_key</c>.
    /// </summary>
    internal async Task<System.Text.Json.Nodes.JsonNode> GenericAsync(
        HttpMethod method, string path, System.Text.Json.Nodes.JsonObject? body, string? idempotencyHeader,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string>? headers = null;
        if (idempotencyHeader is not null && body is not null)
        {
            body = (System.Text.Json.Nodes.JsonObject)body.DeepClone();
            if (body.Remove("idempotency_key", out var key) && key is not null)
            {
                headers = new Dictionary<string, string> { [idempotencyHeader] = key.GetValue<string>() };
            }
        }

        var answer = await SendAsync<System.Text.Json.Nodes.JsonNode>(method, path, body, cancellationToken, headers).ConfigureAwait(false);
        return answer is System.Text.Json.Nodes.JsonObject { Count: 1 } only && only["data"] is { } data ? data.DeepClone() : answer;
    }

    internal Task<T> GetAsync<T>(string path, CancellationToken cancellationToken) =>
        SendAsync<T>(HttpMethod.Get, path, null, cancellationToken);

    internal Task<T> PostAsync<T>(string path, object? body, CancellationToken cancellationToken) =>
        SendAsync<T>(HttpMethod.Post, path, body, cancellationToken);

    /// <summary>The <c>data</c> member of a <c>{"data": ...}</c> answer.</summary>
    internal async Task<T> DataAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken) =>
        (await SendAsync<DataEnvelope<T>>(method, path, body, cancellationToken).ConfigureAwait(false)).Data;

    internal async Task<AttachmentDownload> DownloadAsync(string path, CancellationToken cancellationToken)
    {
        var (response, content) = await ExchangeAsync(HttpMethod.Get, path, null, "*/*", cancellationToken).ConfigureAwait(false);
        using (response)
        {
            return new AttachmentDownload
            {
                Content = content,
                ContentType = RawHeader(response.Content.Headers, "Content-Type"),
                Filename = FileName(RawHeader(response.Content.Headers, "Content-Disposition")),
            };
        }
    }

    /// <summary>Returns a 2xx answer with its whole body; anything else is thrown.</summary>
    private async Task<(HttpResponseMessage Response, byte[] Content)> ExchangeAsync(
        HttpMethod method, string path, object? body, string accept, CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        using var request = new HttpRequestMessage(method, _baseUrl + path);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + _apiKey);
        request.Headers.TryAddWithoutValidation("Accept", accept);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        // SocketsHttpHandler re-sends a request without content, up to three times, when the connection drops before an
        // answer. This client never retries, so every request has content, empty when there is no body.
        request.Content = new ByteArrayContent(body is null ? [] : JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), Json));
        if (body is not null)
        {
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (_timeout > TimeSpan.Zero)
        {
            timeout.CancelAfter(_timeout);
        }

        HttpResponseMessage response;
        byte[] content;
        try
        {
            // SendAsync buffers the body, so the token covers the whole exchange.
            response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
            content = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Either our timer, or the timeout of an HttpClient the caller passed in.
            var limit = timeout.IsCancellationRequested ? _timeout : _http.Timeout;
            throw new PrawnwireException(0, "timeout",
                string.Create(CultureInfo.InvariantCulture, $"The request timed out after {(long)limit.TotalMilliseconds} ms."),
                innerException: exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            throw new PrawnwireException(0, "network_error", "Could not reach the Prawnwire API: " + exception.Message,
                innerException: exception);
        }

        if (response.IsSuccessStatusCode)
        {
            return (response, content);
        }

        using (response)
        {
            throw Refusal(response, content);
        }
    }

    private static PrawnwireException InvalidResponse(int status, Exception? cause) =>
        new(status, "invalid_response", "The API answered with a body that is not valid JSON.", innerException: cause);

    /// <summary>The error for a non-2xx answer, read by the shape of the body and not by the route.</summary>
    private static PrawnwireException Refusal(HttpResponseMessage response, byte[] content)
    {
        var status = (int)response.StatusCode;
        object code = "http_error";
        var message = string.Create(CultureInfo.InvariantCulture, $"Request failed with status {status}.");
        try
        {
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(content));
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("ErrorCode", out var number) && number.ValueKind == JsonValueKind.Number &&
                    number.TryGetInt32(out var errorCode))
                {
                    code = errorCode;
                    message = Text(root, "Message") ?? message;
                }
                else if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                {
                    code = Text(error, "code") ?? code;
                    message = Text(error, "message") ?? message;
                }
            }
        }
        catch (JsonException)
        {
            // A proxy's HTML or an empty body: the status is all there is to say.
        }

        return new PrawnwireException(status, code, message, status == 429 ? RetryAfter(response) : null);
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? RawHeader(HttpHeaders headers, string name) =>
        headers.NonValidated.TryGetValues(name, out var values) ? values.ToString() : null;

    private static int? RetryAfter(HttpResponseMessage response)
    {
        var header = RawHeader(response.Headers, "Retry-After")?.Trim();
        if (string.IsNullOrEmpty(header))
        {
            return null;
        }

        if (header.All(char.IsAsciiDigit))
        {
            return int.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ? seconds : int.MaxValue;
        }

        return RetryConditionHeaderValue.TryParse(header, out var value) && value.Date is { } date
            ? (int)Math.Clamp(Math.Ceiling((date - DateTimeOffset.UtcNow).TotalSeconds), 0, int.MaxValue)
            : null;
    }

    // HttpClient's own parser gives up on names the percent-encoding left with quotes or brackets in them.
    private static string? FileName(string? disposition)
    {
        if (disposition is null)
        {
            return null;
        }

        var exact = ExactFileName().Match(disposition);
        if (exact.Success)
        {
            return Uri.UnescapeDataString(exact.Groups[1].Value.Trim());
        }

        var plain = PlainFileName().Match(disposition);
        return plain.Success ? plain.Groups[1].Value : null;
    }

    [GeneratedRegex(@"filename\*=UTF-8''([^;]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExactFileName();

    [GeneratedRegex("filename=\"([^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlainFileName();

    private sealed class DataEnvelope<T>
    {
        [JsonRequired]
        public T Data { get; init; } = default!;
    }
}
