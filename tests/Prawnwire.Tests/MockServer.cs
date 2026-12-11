using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Prawnwire.Tests;

/// <summary>A request as it was on the wire: the target is not decoded.</summary>
internal sealed record MockRequest(
    int Connection, string Method, string Target, IReadOnlyDictionary<string, string> Headers, byte[] Body);

/// <summary>What to answer. <see cref="Hang"/> never answers; <see cref="Close"/> drops the connection.</summary>
internal sealed record Reply(int Status, IReadOnlyDictionary<string, string> Headers, byte[] Body)
{
    public static readonly Reply Hang = new(0, new Dictionary<string, string>(), []);
    public static readonly Reply Close = new(-1, new Dictionary<string, string>(), []);

    public static Reply Json(string body, int status = 200) =>
        new(status, new Dictionary<string, string> { ["content-type"] = "application/json" }, Encoding.UTF8.GetBytes(body));
}

/// <summary>
/// A real HTTP/1.1 server on a free port of 127.0.0.1. Written on raw sockets so the tests see the exact request target
/// and can close or hold a connection.
/// </summary>
internal sealed class MockServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentBag<Task> _connections = [];
    private readonly TaskCompletionSource _received = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Func<MockRequest, Reply> _handle;
    private readonly Task _accepting;

    public MockServer(Func<MockRequest, Reply> handle)
    {
        _handle = handle;
        _listener.Start();
        BaseUrl = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/v1";
        _accepting = AcceptAsync();
    }

    public string BaseUrl { get; }

    public ConcurrentQueue<MockRequest> Requests { get; } = new();

    /// <summary>Completes when the first request has been read.</summary>
    public Task Received => _received.Task;

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        await _accepting;
        await Task.WhenAll(_connections);
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            for (var number = 1; ; number++)
            {
                var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                _connections.Add(ServeAsync(client, number));
            }
        }
        catch (Exception) when (_stop.IsCancellationRequested)
        {
            // Disposal. Stop() can land between two accepts, and AcceptTcpClientAsync then reports that the listener
            // is not listening before it looks at the cancelled token.
        }
    }

    private async Task ServeAsync(TcpClient client, int connection)
    {
        using (client)
        {
            var stream = client.GetStream();
            var buffer = new List<byte>();
            try
            {
                while (await ReadRequestAsync(stream, buffer, connection) is { } request)
                {
                    Requests.Enqueue(request);
                    _received.TrySetResult();
                    var reply = _handle(request);
                    if (reply == Reply.Close)
                    {
                        return;
                    }

                    if (reply == Reply.Hang)
                    {
                        await Task.Delay(Timeout.Infinite, _stop.Token);
                    }

                    var head = new StringBuilder($"HTTP/1.1 {reply.Status} Mock\r\n");
                    foreach (var (name, value) in reply.Headers)
                    {
                        head.Append($"{name}: {value}\r\n");
                    }

                    head.Append($"content-length: {reply.Body.Length}\r\n\r\n");
                    byte[] bytes = [.. Encoding.Latin1.GetBytes(head.ToString()), .. reply.Body];
                    await stream.WriteAsync(bytes, _stop.Token);
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException)
            {
                // Disposal, or the client gave up on the connection.
            }
        }
    }

    private async Task<MockRequest?> ReadRequestAsync(NetworkStream stream, List<byte> buffer, int connection)
    {
        var chunk = new byte[4096];
        async Task<bool> FillAsync()
        {
            var read = await stream.ReadAsync(chunk, _stop.Token);
            buffer.AddRange(chunk.AsSpan(0, read));
            return read > 0;
        }

        int end;
        while ((end = Encoding.Latin1.GetString([.. buffer]).IndexOf("\r\n\r\n", StringComparison.Ordinal)) < 0)
        {
            if (!await FillAsync())
            {
                return null;
            }
        }

        var lines = Encoding.Latin1.GetString([.. buffer], 0, end).Split("\r\n");
        var requestLine = lines[0].Split(' ');
        var headers = lines[1..]
            .Select(line => line.Split(':', 2))
            .ToDictionary(pair => pair[0], pair => pair[1].Trim(), StringComparer.OrdinalIgnoreCase);
        var length = headers.TryGetValue("content-length", out var value) ? int.Parse(value) : 0;
        buffer.RemoveRange(0, end + 4);
        while (buffer.Count < length)
        {
            if (!await FillAsync())
            {
                return null;
            }
        }

        var body = buffer.GetRange(0, length).ToArray();
        buffer.RemoveRange(0, length);
        return new MockRequest(connection, requestLine[0], requestLine[1], headers, body);
    }
}
