using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Prawnwire.Tests;

/// <summary>Every case of cases.json against a real local HTTP server.</summary>
[Collection("environment")]
[TestCaseOrderer("Prawnwire.Tests.GuardLast", "Prawnwire.Tests")]
public sealed class ConformanceTests(ExecutionLog log) : IClassFixture<ExecutionLog>
{
    private const string KeyVariable = "PRAWNWIRE_API_KEY";

    // The shared missing-key message names the Node constructor. This SDK names its own.
    private const string NodeMissingKey =
        "No API key. Pass one to new Prawnwire(apiKey) or set the PRAWNWIRE_API_KEY environment variable.";

    private const string DotnetMissingKey =
        "No API key. Pass one to new PrawnwireClient(apiKey) or set the PRAWNWIRE_API_KEY environment variable.";

    public static TheoryData<string> CaseIds => CasesFile.Ids(CasesFile.Cases);

    [Theory]
    [MemberData(nameof(CaseIds))]
    public async Task Case(string id)
    {
        log.Ran(id);
        var @case = CasesFile.Cases.Single(entry => entry.GetProperty("id").GetString() == id);
        var operation = @case.GetProperty("operation").GetString()!;
        var request = @case.GetProperty("request");
        var response = @case.GetProperty("response");
        var mismatches = new List<string>();

        await using var server = new MockServer(seen =>
        {
            var reason = request.ValueKind == JsonValueKind.Null ? "this case expects no request" : Mismatch(request, seen);
            if (reason is null)
            {
                return Answer(response);
            }

            mismatches.Add(reason);
            return Reply.Json(JsonSerializer.Serialize(new { mismatch = reason }), 599);
        });

        var (result, error) = await RunAsync(@case, operation, server.BaseUrl);

        var expect = @case.GetProperty("expect");
        var expectedCount = expect.TryGetProperty("requestCount", out var count)
            ? count.GetInt32()
            : operation == "client.construct" ? 0 : 1;
        if (expectedCount > 0)
        {
            // A timed out request may still be on its way into the server.
            await server.Received.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.True(mismatches.Count == 0, $"{@case.GetProperty("description")} {string.Join("; ", mismatches)}");
        Assert.Equal(expectedCount, server.Requests.Count);

        if (expect.TryGetProperty("error", out var expected))
        {
            Assert.True(error is not null, $"expected an error, got {(result is null ? "nothing" : Neutral.Result(result))}");
            AssertError(expected, error);
            return;
        }

        Assert.True(error is null, error?.ToString());
        var actual = Neutral.Result(result);
        Assert.True(Neutral.Same(actual, expect.GetProperty("result")),
            $"result {actual.GetRawText()} != {expect.GetProperty("result").GetRawText()}");
        if (expect.TryGetProperty("absentKeys", out var absent))
        {
            Assert.All(absent.EnumerateArray(), key => Assert.False(actual.TryGetProperty(key.GetString()!, out _)));
        }
    }

    [Fact]
    public void ZzEveryCaseRan() => Assert.Equal(CasesFile.Cases.Count, log.Count);

    private static async Task<(object? Result, PrawnwireException? Error)> RunAsync(
        JsonElement @case, string operation, string baseUrl)
    {
        var config = @case.TryGetProperty("client", out var client) ? client : JsonDocument.Parse("{}").RootElement;
        var before = Environment.GetEnvironmentVariable(KeyVariable);
        Environment.SetEnvironmentVariable(KeyVariable,
            config.TryGetProperty("env", out var env) && env.TryGetProperty(KeyVariable, out var value) ? value.GetString() : null);
        try
        {
            var options = new PrawnwireClientOptions
            {
                ApiKey = config.TryGetProperty("apiKey", out var key)
                    ? key.GetString()
                    : CasesFile.Constants.GetProperty("apiKey").GetString(),
                BaseUrl = config.TryGetProperty("baseUrl", out var url)
                    ? url.GetString()!.Replace("{MOCK_BASE}", baseUrl)
                    : baseUrl,
            };
            if (config.TryGetProperty("timeoutMs", out var timeout))
            {
                options.Timeout = TimeSpan.FromMilliseconds(timeout.GetInt32());
            }

            var prawnwire = new PrawnwireClient(options);
            if (operation == "client.construct")
            {
                return (null, null);
            }

            using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            return (await CallAsync(prawnwire, operation, @case.GetProperty("input"), guard.Token), null);
        }
        catch (PrawnwireException exception)
        {
            return (null, exception);
        }
        finally
        {
            Environment.SetEnvironmentVariable(KeyVariable, before);
        }
    }

    private static async Task<object?> CallAsync(PrawnwireClient client, string operation, JsonElement input, CancellationToken ct)
    {
        string Text(string name) => input.GetProperty(name).GetString()!;
        T In<T>(params string[] positional) => Neutral.Bind<T>(input, positional);
        T Member<T>(string name) => Neutral.Bind<T>(input.GetProperty(name));
        T? Optional<T>(params string[] positional)
            where T : class =>
            input.EnumerateObject().Any(entry => !positional.Contains(entry.Name)) ? In<T>(positional) : null;
        bool IsOne(string name) => input.GetProperty(name).ValueKind == JsonValueKind.String;

        switch (operation)
        {
            case "me": return await client.MeAsync(ct);
            case "domains.list": return await client.Domains.ListAsync(ct);
            case "members.list": return await client.Members.ListAsync(ct);
            case "plans.list": return await client.Plans.ListAsync(ct);
            case "emails.send": return await client.Emails.SendAsync(In<SendEmailRequest>(), ct);
            case "emails.sendBatch": return await client.Emails.SendBatchAsync(Member<SendEmailRequest[]>("messages"), ct);
            case "emails.list": return await client.Emails.ListAsync(Optional<ListEmailsRequest>(), ct);
            case "emails.get": return await client.Emails.GetAsync(Text("id"), ct);
            case "suppressions.list": return await client.Suppressions.ListAsync(Optional<ListSuppressionsRequest>(), ct);
            case "suppressions.create":
                return IsOne("addresses")
                    ? await client.Suppressions.CreateAsync(Text("addresses"), ct)
                    : await client.Suppressions.CreateAsync(Member<string[]>("addresses"), ct);
            case "suppressions.delete":
                return IsOne("addresses")
                    ? await client.Suppressions.DeleteAsync(Text("addresses"), ct)
                    : await client.Suppressions.DeleteAsync(Member<string[]>("addresses"), ct);
            case "contacts.upsert": return await client.Contacts.UpsertAsync(In<UpsertContactRequest>(), ct);
            case "contacts.list": return await client.Contacts.ListAsync(Optional<ListContactsRequest>(), ct);
            case "contacts.recent":
                int? limit = input.TryGetProperty("limit", out var value) ? value.GetInt32() : null;
                return await client.Contacts.RecentAsync(Text("event"), limit, ct);
            case "contacts.get": return await client.Contacts.GetAsync(Text("contactId"), ct);
            case "contacts.addTag":
                return input.TryGetProperty("userId", out _)
                    ? await client.Contacts.AddTagByUserIdAsync(Text("userId"), Text("tag"), ct)
                    : await client.Contacts.AddTagAsync(Text("email"), Text("tag"), ct);
            case "contacts.removeTag":
                return input.TryGetProperty("userId", out _)
                    ? await client.Contacts.RemoveTagByUserIdAsync(Text("userId"), Text("tag"), ct)
                    : await client.Contacts.RemoveTagAsync(Text("email"), Text("tag"), ct);
            case "emails.sendWithTemplate": return await client.Emails.SendWithTemplateAsync(In<SendWithTemplateRequest>(), ct);
            case "emails.sendBatchWithTemplates":
                return await client.Emails.SendBatchWithTemplatesAsync(Member<SendWithTemplateRequest[]>("messages"), ct);
            case "lists.list": return await client.Lists.ListAsync(ct);
            case "fields.list": return await client.Fields.ListAsync(ct);
            case "tags.list": return await client.Tags.ListAsync(ct);
            case "hooks.create": return await client.Hooks.CreateAsync(In<CreateHookRequest>(), ct);
            case "hooks.delete":
                await client.Hooks.DeleteAsync(Text("hookId"), ct);
                return null;
            case "agentMailboxes.create":
                return await client.AgentMailboxes.CreateAsync(In<CreateAgentMailboxRequest>(), ct);
            case "agentMailboxes.list": return await client.AgentMailboxes.ListAsync(Optional<CursorPageRequest>(), ct);
            case "agentMailboxes.get": return await client.AgentMailboxes.GetAsync(Text("address"), ct);
            case "agentMailboxes.update":
                return await client.AgentMailboxes.UpdateAsync(Text("address"), Member<UpdateAgentMailboxRequest>("changes"), ct);
            case "agentMailboxes.delete": return await client.AgentMailboxes.DeleteAsync(Text("address"), ct);
            case "agentMailboxes.createKey":
                var options = input.TryGetProperty("options", out _) ? Member<MailboxKeyOptions>("options") : null;
                return await client.AgentMailboxes.CreateKeyAsync(Text("address"), options, ct);
            case "agentMailboxes.getPolicy": return await client.AgentMailboxes.GetPolicyAsync(Text("address"), ct);
            case "agentMailboxes.updatePolicy":
                return await client.AgentMailboxes.UpdatePolicyAsync(
                    Text("address"), Member<UpdateAgentPolicyRequest>("changes"), ct);
            case "agentMailboxes.replaceRules":
                return await client.AgentMailboxes.ReplaceRulesAsync(Text("address"), Member<ReplaceRulesRequest>("rules"), ct);
            case "agentMailboxes.messages.list":
                return await client.AgentMailboxes.Messages.ListAsync(
                    Text("address"), Optional<ListAgentMessagesRequest>("address"), ct);
            case "agentMailboxes.messages.get":
                return await client.AgentMailboxes.Messages.GetAsync(Text("address"), Text("id"), ct);
            case "agentMailboxes.messages.send":
                return await client.AgentMailboxes.Messages.SendAsync(
                    Text("address"), In<SendAgentMessageRequest>("address"), ct);
            case "agentMailboxes.messages.downloadAttachment":
                return await client.AgentMailboxes.Messages.DownloadAttachmentAsync(
                    Text("address"), Text("id"), Text("attachmentId"), ct);
            case "agentMailboxes.messages.move":
                return await client.AgentMailboxes.Messages.MoveAsync(Text("address"), Text("id"), Text("folder"), ct);
            case "agentMailboxes.messages.setLabels":
                return await client.AgentMailboxes.Messages.SetLabelsAsync(
                    Text("address"), Text("id"), Member<LabelChanges>("changes"), ct);
            case "agentMailboxes.threads.list":
                return await client.AgentMailboxes.Threads.ListAsync(Text("address"), Optional<CursorPageRequest>("address"), ct);
            case "agentMailboxes.threads.get":
                return await client.AgentMailboxes.Threads.GetAsync(Text("address"), Text("threadId"), ct);
            case "agentWebhooks.create":
                return await client.AgentWebhooks.CreateAsync(In<CreateAgentWebhookRequest>(), ct);
            case "agentWebhooks.list": return await client.AgentWebhooks.ListAsync(ct);
            case "agentWebhooks.get": return await client.AgentWebhooks.GetAsync(Text("id"), ct);
            case "agentWebhooks.delete":
                await client.AgentWebhooks.DeleteAsync(Text("id"), ct);
                return null;
            case "agentWebhooks.deliveries":
                return await client.AgentWebhooks.DeliveriesAsync(Text("id"), Optional<ListDeliveriesRequest>("id"), ct);
            case "agentWebhooks.test": return await client.AgentWebhooks.TestAsync(Text("id"), ct);
            case "agentWebhooks.resend":
                return await client.AgentWebhooks.ResendAsync(Text("id"), Text("deliveryId"), ct);
            default:
                if (GenericOperations.Table.TryGetValue(operation, out var generic))
                {
                    return await CallGenericAsync(client, generic, input, ct);
                }

                throw new NotSupportedException($"The harness has no call for {operation}.");
        }
    }

    private static async Task<object?> CallGenericAsync(
        PrawnwireClient client,
        (string Style, string[] Path, Func<PrawnwireClient, string[], System.Text.Json.Nodes.JsonObject?, CancellationToken, Task<System.Text.Json.Nodes.JsonNode>> Call) generic,
        JsonElement input,
        CancellationToken ct)
    {
        var rest = System.Text.Json.Nodes.JsonNode.Parse(input.GetRawText())!.AsObject();
        var ids = new string[generic.Path.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = rest[generic.Path[i]]!.GetValue<string>();
            rest.Remove(generic.Path[i]);
        }

        var payload = rest.Count == 0 ? null : WireNames.ToWire(rest, generic.Style)!.AsObject();
        return await generic.Call(client, ids, payload, ct);
    }

    private static void AssertError(JsonElement expected, PrawnwireException error)
    {
        Assert.Equal(expected.GetProperty("status").GetInt32(), error.Status);
        var code = expected.GetProperty("code");
        object expectedCode = code.ValueKind == JsonValueKind.Number ? code.GetInt32() : code.GetString()!;
        Assert.Equal(expectedCode, error.Code);

        var message = expected.GetProperty("message").GetString()!;
        message = message == NodeMissingKey ? DotnetMissingKey : message;
        if (expected.TryGetProperty("messageExact", out var exact) && !exact.GetBoolean())
        {
            Assert.StartsWith(message, error.Message);
        }
        else
        {
            Assert.Equal(message, error.Message);
        }

        var retryAfter = expected.GetProperty("retryAfter");
        Assert.Equal(retryAfter.ValueKind == JsonValueKind.Null ? null : retryAfter.GetInt32(), error.RetryAfter);
    }

    private static Reply Answer(JsonElement response)
    {
        if (response.TryGetProperty("behavior", out var behavior))
        {
            return behavior.GetString() switch
            {
                "hang" => Reply.Hang,
                "closeConnection" => Reply.Close,
                var other => throw new NotSupportedException($"Unknown behavior {other}."),
            };
        }

        var headers = response.TryGetProperty("headers", out var given)
            ? given.Deserialize<Dictionary<string, string>>()!
            : [];
        var body = response.TryGetProperty("body", out var json) ? Encoding.UTF8.GetBytes(json.GetRawText())
            : response.TryGetProperty("bodyText", out var text) ? Encoding.UTF8.GetBytes(text.GetString()!)
            : response.GetProperty("bodyBase64").GetBytesFromBase64();
        return new Reply(response.GetProperty("status").GetInt32(), headers, body);
    }

    /// <summary>Why the request the server saw differs from <c>case.request</c>, or null when it matches.</summary>
    private static string? Mismatch(JsonElement expected, MockRequest seen)
    {
        if (seen.Method != expected.GetProperty("method").GetString())
        {
            return $"method {seen.Method}";
        }

        var parts = seen.Target.Split('?', 2);
        if (parts[0] != "/v1" + expected.GetProperty("path").GetString())
        {
            return $"path {parts[0]}";
        }

        static string Decode(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));
        var pairs = parts.Length == 1
            ? []
            : parts[1].Split('&').Select(pair => pair.Split('=', 2)).Select(pair => (Name: Decode(pair[0]), Value: Decode(pair[1])))
                .ToList();
        var exact = expected.GetProperty("query").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        var patterns = expected.TryGetProperty("queryMatches", out var matches)
            ? matches.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!)
            : [];
        if (!pairs.Select(p => p.Name).Order().SequenceEqual(exact.Keys.Concat(patterns.Keys).Order()))
        {
            return $"query {(parts.Length > 1 ? parts[1] : "(none)")}";
        }

        foreach (var (name, value) in pairs)
        {
            if (exact.TryGetValue(name, out var wanted) ? value != wanted : !Regex.IsMatch(value, patterns[name]))
            {
                return $"query {name}={value}";
            }
        }

        if (expected.TryGetProperty("headers", out var headers))
        {
            foreach (var header in headers.EnumerateObject())
            {
                var value = seen.Headers.GetValueOrDefault(header.Name);
                if (header.Name.Equals("content-type", StringComparison.OrdinalIgnoreCase))
                {
                    value = value?.Split(';')[0].Trim();
                }

                if (value != header.Value.GetString())
                {
                    return $"header {header.Name}={value}";
                }
            }
        }

        if (expected.TryGetProperty("headersMatch", out var headerPatterns))
        {
            foreach (var header in headerPatterns.EnumerateObject())
            {
                var value = seen.Headers.GetValueOrDefault(header.Name);
                if (value is null || !Regex.IsMatch(value, header.Value.GetString()!))
                {
                    return $"header {header.Name}={value}";
                }
            }
        }

        if (!expected.TryGetProperty("body", out var body))
        {
            return seen.Body.Length > 0 ? "unexpected body"
                : seen.Headers.ContainsKey("content-type") ? "a request without a body sent a content-type"
                : null;
        }

        try
        {
            using var sent = JsonDocument.Parse(seen.Body);
            return Neutral.Same(sent.RootElement, body) ? null : $"body {sent.RootElement.GetRawText()} != {body.GetRawText()}";
        }
        catch (JsonException)
        {
            return $"body is not JSON: {Encoding.UTF8.GetString(seen.Body)}";
        }
    }
}
