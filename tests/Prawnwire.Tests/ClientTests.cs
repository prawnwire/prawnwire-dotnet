using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Prawnwire.Tests;

/// <summary>What the shared cases cannot reach: .NET's connection pool, logging, cancellation and registration.</summary>
[Collection("environment")]
public sealed class ClientTests
{
    private const string Key = "pw_test_abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ";

    private const string MeAnswer =
        """{"org":{"id":"o","name":"Example Co","slug":"example-co"},"key":{"id":"k","name":"n","prefix":"p","test":true}}""";

    private static readonly SendEmailRequest Message = new() { From = "ada@example.com", To = "grace@example.org", Text = "Hi" };

    // .NET retries some requests by itself, and most readily on a connection it reuses.
    [Theory]
    [InlineData("send")]
    [InlineData("get")]
    [InlineData("delete")]
    [InlineData("bodiless post")]
    public async Task ARequestDroppedOnAReusedConnectionIsNotRepeated(string kind)
    {
        var answered = 0;
        await using var server = new MockServer(_ => answered++ == 0 ? Reply.Json(MeAnswer) : Reply.Close);
        var client = new PrawnwireClient(new PrawnwireClientOptions { ApiKey = Key, BaseUrl = server.BaseUrl });
        await client.MeAsync();

        var error = await Assert.ThrowsAsync<PrawnwireException>(() => kind switch
        {
            "send" => client.Emails.SendAsync(Message),
            "get" => client.MeAsync(),
            "delete" => client.AgentWebhooks.DeleteAsync("id"),
            _ => client.AgentWebhooks.TestAsync("id"),
        });

        Assert.Equal("network_error", error.Code);
        Assert.Equal([1, 1], server.Requests.Select(request => request.Connection));
    }

    [Fact]
    public async Task ACancelledCallIsNotReportedAsAPrawnwireError()
    {
        await using var server = new MockServer(_ => Reply.Hang);
        var client = new PrawnwireClient(new PrawnwireClientOptions { ApiKey = Key, BaseUrl = server.BaseUrl });
        using var caller = new CancellationTokenSource();

        var call = client.MeAsync(caller.Token);
        await server.Received.WaitAsync(TimeSpan.FromSeconds(5));
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
    }

    [Fact]
    public async Task AnHttpDateInRetryAfterThatHasPassedMeansNoWait()
    {
        await using var server = new MockServer(_ => new Reply(
            429, new Dictionary<string, string> { ["retry-after"] = "Thu, 01 Jan 2026 00:00:00 GMT" }, []));
        var client = new PrawnwireClient(new PrawnwireClientOptions { ApiKey = Key, BaseUrl = server.BaseUrl });

        var error = await Assert.ThrowsAsync<PrawnwireException>(() => client.MeAsync());

        Assert.Equal(0, error.RetryAfter);
    }

    [Fact]
    public async Task TheRegisteredClientWorksAndNeverLogsTheKey()
    {
        await using var server = new MockServer(_ => Reply.Json(MeAnswer));
        var logs = new CapturingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        services.AddPrawnwire(options =>
        {
            options.ApiKey = Key;
            options.BaseUrl = server.BaseUrl;
        });
        await using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<PrawnwireClient>();
        var me = await client.MeAsync();

        Assert.Equal("example-co", me.Org.Slug);
        Assert.Equal("Bearer " + Key, Assert.Single(server.Requests).Headers["authorization"]);
        // The factory did log the request headers, with the key's one redacted.
        Assert.Contains(logs.Messages, message => message.Contains("Authorization: *", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Messages, message => message.Contains(Key, StringComparison.Ordinal));
        Assert.DoesNotContain(Key, client.ToString());
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Enqueue(formatter(state, exception) + exception);

        public void Dispose()
        {
        }
    }
}
