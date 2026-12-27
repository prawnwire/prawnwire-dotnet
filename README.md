# Prawnwire

The official .NET client for the [Prawnwire](https://prawnwire.com) email API. It targets .NET 8 and later, uses
`System.Text.Json`, is annotated for nullable reference types and never retries a request behind your back.

```sh
dotnet add package Prawnwire
```

## Send an email

Create an API key in the Prawnwire console with the `email:send` scope. Send from an address on one of your verified
domains.

```csharp
using Prawnwire;

var client = new PrawnwireClient(); // reads PRAWNWIRE_API_KEY, or pass the key: new PrawnwireClient(apiKey)

var sent = await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Ada <ada@example.com>",
    To = "grace@example.org", // or ["grace@example.org", "linus@example.org"]
    Subject = "Welcome",
    Text = "Hi Grace, welcome aboard.",
    Html = "<p>Hi Grace, welcome aboard.</p>",
    Tag = "welcome",
    Metadata = new Dictionary<string, string> { ["plan"] = "pro" },
    Attachments = [new EmailAttachment { Filename = "guide.pdf", Content = pdfBytes, ContentType = "application/pdf" }],
}, cancellationToken);

Console.WriteLine($"{sent.MessageId} {sent.SubmittedAt}");
```

A message needs `From`, at least one `To`, and `Text`, `Html` or both. The other properties are `Cc`, `Bcc`, `ReplyTo`,
`Subject`, `Headers` (`new() { { "X-Campaign", "onboarding" } }`, or a dictionary), `Tag`, `Metadata`, `Attachments`,
`MessageStream` and `TrackOpens` (accepted and ignored until open tracking ships). Attachment `Content` is a `byte[]`, or
a string that is already base64. Several addresses are sent comma separated, so put a display name that contains a comma
in quotes: `"\"Doe, Jane\" <jane@example.org>"`.

Limits: 50 recipients across To, Cc and Bcc, and 10 MB per message including attachments.

## Send a batch

`SendBatchAsync` sends up to 500 messages in one request and returns one result per message, in order. A message the
API refuses does not throw; check `Ok`.

```csharp
var results = await client.Emails.SendBatchAsync(users.Select(user => new SendEmailRequest
{
    From = "Ada <ada@example.com>",
    To = user,
    Subject = "Your weekly summary",
    Text = "Here is your week.",
}), cancellationToken);

foreach (var (user, result) in users.Zip(results))
{
    Console.WriteLine(result.Ok ? $"{user} {result.MessageId}" : $"{user} {result.ErrorCode} {result.Message}");
}
```

## Send with a template

Write a template once, then send it with the values for each message.

```csharp
await client.Templates.CreateAsync(new JsonObject
{
    ["Name"] = "Receipt",
    ["Alias"] = "receipt",
    ["Subject"] = "Receipt {{receipt_id}}",
    ["HtmlBody"] = "<p>Hi {{name}}, thanks for your order.</p>",
});

var sent = await client.Emails.SendWithTemplateAsync(new SendWithTemplateRequest
{
    From = "Northwind <billing@example.com>",
    To = "ada@example.com",
    TemplateAlias = "receipt", // or TemplateId = 7
    TemplateModel = new Dictionary<string, object?> { ["name"] = "Ada", ["receipt_id"] = "R-7" },
});
Console.WriteLine(sent.MessageId);
```

A `SendWithTemplateRequest` has the properties of `SendEmailRequest` except `Subject`, `Html` and `Text`, plus `TemplateId` or `TemplateAlias` and
`TemplateModel`. The keys of the model are yours and are never renamed. A value the template writes outside any section is required:
leave it out and the call throws a `PrawnwireException` with code 1120. `SendBatchWithTemplatesAsync(messages)` sends up to 500 and
returns one result per message, like `SendBatchAsync`.

The template routes are Postmark style, so `Templates.ListAsync`, `GetAsync`, `EditAsync`, `DeleteAsync`, `StatsAsync` and `ValidateAsync` take
and return `JsonObject`s with PascalCase names (`TemplateId`, `HtmlBody`). They need the `templates` scope.

## Dependency injection

`AddPrawnwire` registers `PrawnwireClient` on top of `IHttpClientFactory`, with the `Authorization` header redacted
from the factory's logs.

```csharp
builder.Services.AddPrawnwire(options =>
{
    options.ApiKey = builder.Configuration["Prawnwire:ApiKey"]; // null reads PRAWNWIRE_API_KEY
});

// Then take it as a constructor argument.
public sealed class WelcomeMailer(PrawnwireClient prawnwire)
{
    public Task SendAsync(string to, CancellationToken cancellationToken) =>
        prawnwire.Emails.SendAsync(
            new SendEmailRequest { From = "ada@example.com", To = to, Subject = "Welcome", Text = "Hello." },
            cancellationToken);
}
```

`AddPrawnwire` returns the `IHttpClientBuilder`, so you can set a proxy or add a handler. Do not add one that retries:
the API has no idempotency key, so a retried send can deliver twice. The client is registered as transient; do not hold
one in a singleton, or the factory cannot rotate its connections.

Without dependency injection, create one `PrawnwireClient` and share it. It is safe to use from many threads.

## Everything else

| Call | Does | Key scope |
|---|---|---|
| `Emails.ListAsync(request)` | Page of messages: `TotalCount` and `Messages` | `email:read` |
| `Emails.GetAsync(id)` | One message with bodies and delivery events | `email:read` |
| `Suppressions.ListAsync(request)` | Addresses the organization will not send to | `email:read` |
| `Suppressions.CreateAsync(addresses)` | Suppress addresses | `email:send` |
| `Suppressions.DeleteAsync(addresses)` | Reactivate addresses | `email:send` |
| `Domains.ListAsync()` | The organization's domains | `domains:read` |
| `Members.ListAsync()` | The organization's members | `members:read` |
| `MeAsync()` | The organization and key you are authenticated as | none |
| `Plans.ListAsync()` | The plans and Newsletters tiers | none |
| `Contacts.UpsertAsync(contact)` | Create or update a newsletter contact | `contacts:write` |
| `Contacts.ListAsync(request)`, `GetAsync(id)`, `RecentAsync(eventName)` | Read contacts | `contacts:read` |
| `Contacts.AddTagAsync(email, tag)`, `RemoveTagAsync(email, tag)` | Change a contact's tags | `contacts:write` |
| `Lists.ListAsync()`, `Fields.ListAsync()`, `Tags.ListAsync()` | Contact lists, fields and tags | `contacts:read` |
| `Hooks.CreateAsync(hook)`, `Hooks.DeleteAsync(id)` | Webhook endpoints for Newsletters events | `contacts:write` |

Every method takes a `CancellationToken`. Timestamps are ISO 8601 strings. Date filters accept a `DateTimeOffset`, a
`DateTime` or a string such as `"2026-10-01"`.

When updating a contact, a property you do not set is left as it is. `Name = null` clears the name, and a `null` value
in `Fields` clears that field:

```csharp
await client.Contacts.UpsertAsync(new UpsertContactRequest
{
    Email = "grace@example.org",
    Name = null,
    Fields = new Dictionary<string, object?> { ["plan"] = "pro", ["nickname"] = null },
});
```

## Errors

Every failed call throws a `PrawnwireException`:

```csharp
try
{
    await client.Emails.SendAsync(message, cancellationToken);
}
catch (PrawnwireException ex) when (ex.Code is 406)
{
    Console.WriteLine("Every recipient is suppressed.");
}
catch (PrawnwireException ex)
{
    Console.Error.WriteLine($"{ex.Status} {ex.Code} {ex.Message} (retry after {ex.RetryAfter} s)");
}
```

| Property | Meaning |
|---|---|
| `Status` | HTTP status. `0` when there was no response. |
| `Code` | An `int` or a `string`. The send API uses numbers (`10` invalid key, `300` invalid message, `400` From domain not verified, `405` allowance spent, `406` all recipients suppressed, `701` message not found). Agent mailbox and account routes use strings (`"unauthorized"`, `"insufficient_scope"`, `"daily_cap"`). |
| `Message` | The API's explanation. |
| `RetryAfter` | Seconds to wait, from `Retry-After` on a 429; otherwise `null`. |
| `InnerException` | The cause of a network failure or timeout. |

Client codes: `"missing_api_key"`, `"network_error"`, `"timeout"` (30 seconds by default), `"invalid_response"` and
`"http_error"` (an answer that is not the API's JSON). A call you cancel throws `OperationCanceledException`, as .NET
code expects.

The client does not retry on its own, and never sleeps. A send that failed with `timeout` or `network_error` may still
have been accepted.

## Events, audiences and campaigns

The rest of the Newsletters API has one resource each on the client. A call takes its body (or query) as a `JsonObject` and returns a
`JsonNode` under the names the API uses, such as `user_id` and `created_at`, with a lone `data` unwrapped. Documents you write (`blocks`,
`steps`, `criteria`, `fields`, `properties`) are never touched. A contact is also found by `UserId`.

| Resource | Methods |
|---|---|
| `Events` | `SendAsync`, `BatchAsync`, `NamesAsync`, `DeclareAsync` |
| `Contacts` | `BatchAsync`, `DeleteAsync`, `SuppressionAsync`, `SuppressionRemoveAsync`, `AddTagByUserIdAsync`, `RemoveTagByUserIdAsync` |
| `Lists`, `Fields` | `GetAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `SetFooterAsync`; `Fields.CreateAsync`, `Fields.DeleteAsync` |
| `Segments`, `Forms`, `Goals` | `ListAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`; `Segments.CountAsync` |
| `Folders` | `ListAsync`, `CreateAsync`, `RenameAsync`, `DeleteAsync`, `MoveAsync` |
| `Campaigns` | `ListAsync`, `CreateAsync`, `GetAsync`, `UpdateAsync`, `DuplicateAsync`, `SubmitAsync`, `ScheduleAsync`, `PauseAsync`, `ResumeAsync`, `CancelAsync`, `ReportAsync`, `AttachGoalAsync` |
| `Flows` | `ListAsync`, `CreateAsync`, `GetAsync`, `UpdateAsync`, `DuplicateAsync`, `TurnOnAsync`, `TurnOffAsync`, `PauseAsync`, `ResumeAsync`, `StopAsync`, `BackfillAsync`, `ReportAsync` |
| `Newsletters` | `RenderAsync`, `CheckAsync`, `TestAsync` |
| `Themes`, `Footers`, `Components`, `Assets` | `ListAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, plus `SetDefaultAsync`, `GetAsync` and `UploadAsync` where they apply |
| `SendingAddresses` | `ListAsync` |
| `Suppressions` | `SettingsAsync`, `UpdateSettingsAsync` |

```csharp
await client.Events.SendAsync(new JsonObject
{
    ["name"] = "plan_upgraded",
    ["user_id"] = "usr_42",
    ["properties"] = new JsonObject { ["plan"] = "pro" },
    ["idempotency_key"] = "evt-1",
});
var campaign = await client.Campaigns.GetAsync(campaignId);
```

## Agent mailboxes

Give an AI agent or a test runner a mailbox of its own on your verified domain. Create a key with the
`agent_mailboxes` scope (it creates mailboxes and uses the ones it created; `agent_mailboxes:all` uses every one in the
organization). See the [agent mailbox docs](https://docs.prawnwire.com/agents/overview/).

```csharp
// A throwaway mailbox for a sign-up test: it only receives, and deletes itself after an hour.
var startedAt = DateTimeOffset.UtcNow;
var mailbox = await client.AgentMailboxes.CreateAsync(new CreateAgentMailboxRequest
{
    LocalPart = "walk-3",
    Domain = "example.com",
    Name = "Sign-up walk 3",
    Kind = "throwaway",
    ExpiresIn = 3600,
});

// ...trigger the email to mailbox.Address, then read what arrived:
var page = await client.AgentMailboxes.Messages.ListAsync(mailbox.Address, new ListAgentMessagesRequest { Since = startedAt });
if (page.Messages is [var newest, ..])
{
    var mail = await client.AgentMailboxes.Messages.GetAsync(mailbox.Address, newest.Id);
    foreach (var link in mail.Links)
    {
        Console.WriteLine(link.Url);
    }

    // A kept mailbox can send, and answer in a thread:
    await client.AgentMailboxes.Messages.SendAsync("support-agent@example.com", new SendAgentMessageRequest
    {
        To = "ada@example.com",
        Text = "Thanks, we are looking into it.",
        ReplyToMessageId = mail.Id, // the API's reply_to; it is not a Reply-To header
    });
}
```

| Call | Does |
|---|---|
| `AgentMailboxes.CreateAsync(mailbox)` | Create a kept or throwaway mailbox, with a mailbox key if asked |
| `AgentMailboxes.ListAsync(page)`, `GetAsync(address)` | Read mailboxes |
| `AgentMailboxes.UpdateAsync(address, changes)`, `DeleteAsync(address)` | Rename, extend or delete a mailbox |
| `AgentMailboxes.CreateKeyAsync(address, options)` | A `pwmk_` key for hosted MCP and the `prawnwire` command |
| `AgentMailboxes.GetPolicyAsync`, `UpdatePolicyAsync`, `ReplaceRulesAsync` | Caps, pause switch, allow and block lists |
| `AgentMailboxes.Messages.ListAsync`, `GetAsync`, `SendAsync` | Read and send mail |
| `AgentMailboxes.Messages.DownloadAttachmentAsync(address, id, attachmentId)` | `Content`, `ContentType` and `Filename` |
| `AgentMailboxes.Messages.MoveAsync(address, id, folder)` | Move to `inbox`, `archive`, `trash` or `junk`; the answer has the new id |
| `AgentMailboxes.Messages.SetLabelsAsync(address, id, changes)` | Add and remove labels |
| `AgentMailboxes.Threads.ListAsync`, `GetAsync` | Conversations |
| `AgentWebhooks.CreateAsync`, `ListAsync`, `GetAsync`, `DeleteAsync` | Webhook endpoints for mailbox events |
| `AgentWebhooks.DeliveriesAsync`, `TestAsync`, `ResendAsync` | The delivery log, a test event, and sending an event again |

A mailbox you just created may still be `creating`; call `GetAsync` until its `Status` is `ready`.

## Webhooks

Prawnwire signs every delivery with the endpoint's secret. Verify the `Prawnwire-Signature` header against the body
exactly as received, before parsing it. `VerifySignature` returns `false` for a wrong, malformed or expired signature
(older or newer than 300 seconds by default) and never throws.

```csharp
app.MapPost("/webhooks/prawnwire", async (HttpRequest request) =>
{
    using var body = new MemoryStream();
    await request.Body.CopyToAsync(body);

    var genuine = PrawnwireWebhook.VerifySignature(
        body.ToArray(), request.Headers[PrawnwireWebhook.SignatureHeader], webhookSecret);
    if (!genuine)
    {
        return Results.Unauthorized();
    }

    // Parse body.ToArray() here. Deliveries are retried, so use the event's id to handle each once.
    return Results.Ok();
});
```

## Test keys

A key that starts with `pw_test_` runs every check a live key does and answers like a real send, with a `MessageId`,
but queues nothing and counts toward no limit. Use it in CI and local development. Test message ids do not exist in
activity, so `Emails.GetAsync` on one answers code `701`.

## Options

```csharp
var client = new PrawnwireClient(
    new PrawnwireClientOptions
    {
        ApiKey = apiKey,
        BaseUrl = "https://api.prawnwire.com/v1", // default
        Timeout = TimeSpan.FromSeconds(30), // default; TimeSpan.Zero turns it off
    },
    httpClient); // optional: your own HttpClient; its Timeout applies too
```

## Development

The tests run every case of `tests/Prawnwire.Tests/cases.json`, the suite shared by all Prawnwire SDKs, against a local
mock server. No network or real key is needed.

```sh
dotnet test
dotnet pack -o artifacts
```

## License

MIT
