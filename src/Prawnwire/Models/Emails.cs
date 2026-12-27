using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Prawnwire;

/// <summary>
/// A message to send. Set <see cref="Text"/>, <see cref="Html"/> or both. At most 50 recipients across To, Cc and Bcc,
/// and 10 MB including attachments.
/// </summary>
public sealed class SendEmailRequest
{
    /// <summary>The sender on a verified domain, such as <c>Ada &lt;ada@example.com&gt;</c>.</summary>
    [JsonPropertyName("From")]
    public required string From { get; init; }

    /// <summary>At least one recipient.</summary>
    [JsonPropertyName("To")]
    public required Recipients To { get; init; }

    /// <summary>Copy recipients.</summary>
    [JsonPropertyName("Cc")]
    public Recipients? Cc { get; init; }

    /// <summary>Blind copy recipients.</summary>
    [JsonPropertyName("Bcc")]
    public Recipients? Bcc { get; init; }

    /// <summary>Where replies go.</summary>
    [JsonPropertyName("ReplyTo")]
    public Recipients? ReplyTo { get; init; }

    /// <summary>The subject.</summary>
    [JsonPropertyName("Subject")]
    public string? Subject { get; init; }

    /// <summary>The HTML body.</summary>
    [JsonPropertyName("HtmlBody")]
    public string? Html { get; init; }

    /// <summary>The plain text body.</summary>
    [JsonPropertyName("TextBody")]
    public string? Text { get; init; }

    /// <summary>Custom headers.</summary>
    [JsonPropertyName("Headers")]
    public EmailHeaders? Headers { get; init; }

    /// <summary>A free-form tag, filterable in activity.</summary>
    [JsonPropertyName("Tag")]
    public string? Tag { get; init; }

    /// <summary>Up to 10 fields of your own. The keys are sent as written.</summary>
    [JsonPropertyName("Metadata")]
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }

    /// <summary>Attached files.</summary>
    [JsonPropertyName("Attachments")]
    public IReadOnlyList<EmailAttachment>? Attachments { get; init; }

    /// <summary>Accepted and ignored by the API for now.</summary>
    [JsonPropertyName("TrackOpens")]
    public bool? TrackOpens { get; init; }

    /// <summary>Leave unset for transactional mail; <c>broadcast</c> sends newsletter mail.</summary>
    [JsonPropertyName("MessageStream")]
    public string? MessageStream { get; init; }
}

/// <summary>
/// A message to send with a template: the fields of <see cref="SendEmailRequest"/> without a subject or a body, plus the
/// template and the values it writes. Set <see cref="TemplateId"/> or <see cref="TemplateAlias"/>.
/// </summary>
public sealed class SendWithTemplateRequest
{
    /// <summary>The sender on a verified domain.</summary>
    [JsonPropertyName("From")]
    public required string From { get; init; }

    /// <summary>At least one recipient.</summary>
    [JsonPropertyName("To")]
    public required Recipients To { get; init; }

    /// <summary>Copy recipients.</summary>
    [JsonPropertyName("Cc")]
    public Recipients? Cc { get; init; }

    /// <summary>Blind copy recipients.</summary>
    [JsonPropertyName("Bcc")]
    public Recipients? Bcc { get; init; }

    /// <summary>Where replies go.</summary>
    [JsonPropertyName("ReplyTo")]
    public Recipients? ReplyTo { get; init; }

    /// <summary>The template's number.</summary>
    [JsonPropertyName("TemplateId")]
    public int? TemplateId { get; init; }

    /// <summary>The template's alias.</summary>
    [JsonPropertyName("TemplateAlias")]
    public string? TemplateAlias { get; init; }

    /// <summary>The values the template writes. The keys are yours and are sent as written.</summary>
    [JsonPropertyName("TemplateModel")]
    public required IReadOnlyDictionary<string, object?> TemplateModel { get; init; }

    /// <summary>Custom headers.</summary>
    [JsonPropertyName("Headers")]
    public EmailHeaders? Headers { get; init; }

    /// <summary>A free-form tag, filterable in activity.</summary>
    [JsonPropertyName("Tag")]
    public string? Tag { get; init; }

    /// <summary>Up to 10 fields of your own. The keys are sent as written.</summary>
    [JsonPropertyName("Metadata")]
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }

    /// <summary>Attached files.</summary>
    [JsonPropertyName("Attachments")]
    public IReadOnlyList<EmailAttachment>? Attachments { get; init; }

    /// <summary>The stream to send on: <c>outbound</c>, the only one templates use.</summary>
    [JsonPropertyName("MessageStream")]
    public string? MessageStream { get; init; }

    /// <summary>Accepted and ignored by the API.</summary>
    [JsonPropertyName("InlineCss")]
    public bool? InlineCss { get; init; }

    /// <summary>Adds the recipient to your contacts.</summary>
    [JsonPropertyName("AddToContacts")]
    public bool? AddToContacts { get; init; }
}

/// <summary>
/// Custom headers, kept in the order added. Use a collection initializer (<c>new() { { "X-Trace", "abc" } }</c>,
/// where a name may repeat) or assign a <see cref="Dictionary{TKey, TValue}"/>.
/// </summary>
public sealed class EmailHeaders : IEnumerable<EmailHeader>
{
    private readonly List<EmailHeader> _headers = [];

    /// <summary>Adds a header.</summary>
    /// <param name="name">The header name.</param>
    /// <param name="value">Its value.</param>
    public void Add(string name, string value) => _headers.Add(new EmailHeader(name, value));

    /// <summary>Adds a header.</summary>
    /// <param name="header">The header.</param>
    public void Add(EmailHeader header) => _headers.Add(header);

    /// <summary>Headers from a map, in its order.</summary>
    /// <param name="headers">Names and values.</param>
    [return: NotNullIfNotNull(nameof(headers))]
    public static implicit operator EmailHeaders?(Dictionary<string, string>? headers)
    {
        if (headers is null)
        {
            return null;
        }

        var result = new EmailHeaders();
        foreach (var (name, value) in headers)
        {
            result.Add(name, value);
        }

        return result;
    }

    /// <inheritdoc />
    public IEnumerator<EmailHeader> GetEnumerator() => _headers.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A custom header.</summary>
/// <param name="Name">The header name.</param>
/// <param name="Value">Its value.</param>
public sealed record EmailHeader(
    [property: JsonPropertyName("Name")] string Name,
    [property: JsonPropertyName("Value")] string Value);

/// <summary>A file attached to a message.</summary>
public sealed class EmailAttachment
{
    /// <summary>The file name the recipient sees. Executable and script types are refused.</summary>
    [JsonPropertyName("Name")]
    public required string Filename { get; init; }

    /// <summary>The file: a <c>byte[]</c>, or a string that is already base64.</summary>
    [JsonPropertyName("Content")]
    public required AttachmentContent Content { get; init; }

    /// <summary>The MIME type. The API defaults to <c>application/octet-stream</c>.</summary>
    [JsonPropertyName("ContentType")]
    public string? ContentType { get; init; }

    /// <summary>Makes the file inline, referenced from the HTML as <c>cid:&lt;ContentId&gt;</c>.</summary>
    [JsonPropertyName("ContentID")]
    public string? ContentId { get; init; }
}

/// <summary>The bytes of an attachment, held as the base64 text that is sent.</summary>
[JsonConverter(typeof(AttachmentContentConverter))]
public readonly record struct AttachmentContent
{
    private AttachmentContent(string base64) => Base64 = base64;

    /// <summary>The base64 text.</summary>
    public string Base64 { get; }

    /// <summary>Text that is already base64, sent unchanged.</summary>
    /// <param name="base64">The base64 text.</param>
    public static implicit operator AttachmentContent(string base64) => new(base64);

    /// <summary>Raw bytes, encoded for you.</summary>
    /// <param name="bytes">The file's bytes.</param>
    public static implicit operator AttachmentContent(byte[] bytes) => new(Convert.ToBase64String(bytes));

    private sealed class AttachmentContentConverter : JsonConverter<AttachmentContent>
    {
        public override AttachmentContent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetString()!;

        public override void Write(Utf8JsonWriter writer, AttachmentContent value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.Base64);
    }
}

/// <summary>The answer to a message the API accepted for delivery.</summary>
public sealed class SendEmailResult
{
    /// <summary>The recipients as submitted.</summary>
    [JsonPropertyName("To")]
    public string To { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    [JsonPropertyName("SubmittedAt")]
    public string SubmittedAt { get; init; } = "";

    /// <summary>Use it with <see cref="EmailsResource.GetAsync"/>.</summary>
    [JsonPropertyName("MessageID")]
    public string MessageId { get; init; } = "";

    /// <summary>0 for an accepted message.</summary>
    [JsonPropertyName("ErrorCode")]
    public int ErrorCode { get; init; }

    /// <summary><c>OK</c>, or a note such as which recipients were suppressed.</summary>
    [JsonPropertyName("Message")]
    public string Message { get; init; } = "";

    /// <summary><c>broadcast</c> for newsletter mail, otherwise <see langword="null"/>.</summary>
    [JsonPropertyName("MessageStream"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MessageStream { get; init; }

    /// <summary>For a broadcast, the outcome for each recipient.</summary>
    [JsonPropertyName("RecipientResults"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RecipientResult>? RecipientResults { get; init; }
}

/// <summary>One recipient of a broadcast.</summary>
public sealed class RecipientResult
{
    /// <summary>The recipient.</summary>
    [JsonPropertyName("To")]
    public string To { get; init; } = "";

    /// <summary>0 accepted, otherwise the reason for refusal.</summary>
    [JsonPropertyName("ErrorCode")]
    public int ErrorCode { get; init; }

    /// <summary>The API's note.</summary>
    [JsonPropertyName("Message")]
    public string Message { get; init; } = "";

    /// <summary>Set when accepted.</summary>
    [JsonPropertyName("MessageID"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MessageId { get; init; }

    /// <summary>Set when accepted.</summary>
    [JsonPropertyName("SubmittedAt"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SubmittedAt { get; init; }
}

/// <summary>The answer for one message of a batch. A refused message does not throw: check <see cref="Ok"/>.</summary>
public sealed class BatchResult
{
    /// <summary>Whether the message was accepted.</summary>
    [MemberNotNullWhen(true, nameof(To), nameof(SubmittedAt), nameof(MessageId))]
    public bool Ok => ErrorCode == 0;

    /// <summary>0 when accepted, otherwise the reason, such as 300, 400, 405 or 406.</summary>
    [JsonPropertyName("ErrorCode")]
    public int ErrorCode { get; init; }

    /// <summary>The API's note or refusal.</summary>
    [JsonPropertyName("Message")]
    public string Message { get; init; } = "";

    /// <summary>The recipients as submitted, when accepted.</summary>
    [JsonPropertyName("To"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? To { get; init; }

    /// <summary>ISO 8601, when accepted.</summary>
    [JsonPropertyName("SubmittedAt"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SubmittedAt { get; init; }

    /// <summary>The message id, when accepted.</summary>
    [JsonPropertyName("MessageID"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MessageId { get; init; }

    /// <summary><c>broadcast</c> for newsletter mail, otherwise <see langword="null"/>.</summary>
    [JsonPropertyName("MessageStream"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MessageStream { get; init; }

    /// <summary>For a broadcast, the outcome for each recipient.</summary>
    [JsonPropertyName("RecipientResults"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RecipientResult>? RecipientResults { get; init; }
}

/// <summary>Filters for <see cref="EmailsResource.ListAsync"/>. They combine with AND.</summary>
public sealed class ListEmailsRequest
{
    /// <summary>Page size, 1 to 500. The API defaults to 50.</summary>
    public int? Count { get; init; }

    /// <summary>Messages to skip, 0 to 10,000.</summary>
    public int? Offset { get; init; }

    /// <summary><c>queued</c>, <c>sent</c> (or <c>processed</c>) or <c>failed</c>.</summary>
    public string? Status { get; init; }

    /// <summary>An exact recipient across To, Cc and Bcc.</summary>
    public string? Recipient { get; init; }

    /// <summary>An exact sender.</summary>
    public string? FromEmail { get; init; }

    /// <summary>An exact tag.</summary>
    public string? Tag { get; init; }

    /// <summary>Part of the subject.</summary>
    public string? Subject { get; init; }

    /// <summary>Submitted at or after this.</summary>
    public PrawnwireDate? FromDate { get; init; }

    /// <summary>Submitted at or before this.</summary>
    public PrawnwireDate? ToDate { get; init; }

    /// <summary><c>outbound</c> (the default) or <c>broadcast</c>.</summary>
    public string? MessageStream { get; init; }
}

/// <summary>A page of messages, newest first.</summary>
public sealed class EmailList
{
    /// <summary>How many messages match, across all pages.</summary>
    [JsonPropertyName("TotalCount")]
    public int TotalCount { get; init; }

    /// <summary>This page.</summary>
    [JsonPropertyName("Messages")]
    public IReadOnlyList<EmailSummary> Messages { get; init; } = [];
}

/// <summary>An address with its display name.</summary>
public sealed class EmailAddress
{
    /// <summary>The address.</summary>
    [JsonPropertyName("Email")]
    public string Email { get; init; } = "";

    /// <summary>The display name.</summary>
    [JsonPropertyName("Name")]
    public string? Name { get; init; }
}

/// <summary>A message in activity.</summary>
public class EmailSummary
{
    /// <summary>The message id.</summary>
    [JsonPropertyName("MessageID")]
    public string MessageId { get; init; } = "";

    /// <summary><c>outbound</c> or <c>broadcast</c>.</summary>
    [JsonPropertyName("MessageStream")]
    public string MessageStream { get; init; } = "";

    /// <summary>Empty when there is no tag.</summary>
    [JsonPropertyName("Tag")]
    public string Tag { get; init; } = "";

    /// <summary><c>Queued</c>, <c>Sent</c> or <c>Failed</c>.</summary>
    [JsonPropertyName("Status")]
    public string Status { get; init; } = "";

    /// <summary>The sender, with display name if any.</summary>
    [JsonPropertyName("From")]
    public string From { get; init; } = "";

    /// <summary>The subject.</summary>
    [JsonPropertyName("Subject")]
    public string Subject { get; init; } = "";

    /// <summary>To recipients.</summary>
    [JsonPropertyName("To")]
    public IReadOnlyList<EmailAddress> To { get; init; } = [];

    /// <summary>Cc recipients.</summary>
    [JsonPropertyName("Cc")]
    public IReadOnlyList<EmailAddress> Cc { get; init; } = [];

    /// <summary>Bcc recipients.</summary>
    [JsonPropertyName("Bcc")]
    public IReadOnlyList<EmailAddress> Bcc { get; init; } = [];

    /// <summary>Every recipient address, suppressed ones included.</summary>
    [JsonPropertyName("Recipients")]
    public IReadOnlyList<string> Recipients { get; init; } = [];

    /// <summary>When it was submitted, ISO 8601.</summary>
    [JsonPropertyName("ReceivedAt")]
    public string ReceivedAt { get; init; } = "";

    /// <summary>Attachment file names.</summary>
    [JsonPropertyName("Attachments")]
    public IReadOnlyList<string> Attachments { get; init; } = [];

    /// <summary>Always false for now.</summary>
    [JsonPropertyName("TrackOpens")]
    public bool TrackOpens { get; init; }

    /// <summary>Always <c>None</c> for now.</summary>
    [JsonPropertyName("TrackLinks")]
    public string TrackLinks { get; init; } = "";

    /// <summary>The metadata sent with the message.</summary>
    [JsonPropertyName("Metadata")]
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();

    /// <summary>Always false for now.</summary>
    [JsonPropertyName("Sandboxed")]
    public bool Sandboxed { get; init; }
}

/// <summary>A message with its bodies and delivery events.</summary>
public sealed class EmailDetails : EmailSummary
{
    /// <summary>The plain text body, empty when there is none.</summary>
    [JsonPropertyName("TextBody")]
    public string TextBody { get; init; } = "";

    /// <summary>The HTML body, empty when there is none.</summary>
    [JsonPropertyName("HtmlBody")]
    public string HtmlBody { get; init; } = "";

    /// <summary>What happened to the message.</summary>
    [JsonPropertyName("MessageEvents")]
    public IReadOnlyList<EmailEvent> Events { get; init; } = [];
}

/// <summary>A delivery event.</summary>
public sealed class EmailEvent
{
    /// <summary>The recipient, empty for a message-wide event.</summary>
    [JsonPropertyName("Recipient")]
    public string Recipient { get; init; } = "";

    /// <summary>Such as <c>Queued</c>, <c>Sent</c>, <c>Delivered</c> or <c>Bounced</c>.</summary>
    [JsonPropertyName("Type")]
    public string Type { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    [JsonPropertyName("ReceivedAt")]
    public string ReceivedAt { get; init; } = "";

    /// <summary>The event's detail text, such as the receiving server's answer.</summary>
    [JsonPropertyName("Details"), JsonConverter(typeof(SummaryConverter))]
    public string? Details { get; init; }

    // The wire has {"Summary": "..."} or {}.
    private sealed class SummaryConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var details = JsonDocument.ParseValue(ref reader);
            return details.RootElement.ValueKind == JsonValueKind.Object &&
                details.RootElement.TryGetProperty("Summary", out var summary)
                ? summary.GetString()
                : null;
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value);
    }
}

/// <summary>Filters for <see cref="SuppressionsResource.ListAsync"/>. An entry must match all that are set.</summary>
public sealed class ListSuppressionsRequest
{
    /// <summary><c>HardBounce</c> or <c>ManualSuppression</c>.</summary>
    public string? Reason { get; init; }

    /// <summary><c>Recipient</c>, <c>Customer</c> or <c>Admin</c>.</summary>
    public string? Origin { get; init; }

    /// <summary>Suppressed at or after this.</summary>
    public PrawnwireDate? FromDate { get; init; }

    /// <summary>Suppressed at or before this.</summary>
    public PrawnwireDate? ToDate { get; init; }

    /// <summary>One address.</summary>
    public string? EmailAddress { get; init; }
}

/// <summary>An address the organization will not send to.</summary>
public sealed class Suppression
{
    /// <summary>The address.</summary>
    [JsonPropertyName("EmailAddress")]
    public string EmailAddress { get; init; } = "";

    /// <summary><c>HardBounce</c> or <c>ManualSuppression</c>.</summary>
    [JsonPropertyName("SuppressionReason")]
    public string SuppressionReason { get; init; } = "";

    /// <summary><c>Recipient</c>, <c>Customer</c> or <c>Admin</c>.</summary>
    [JsonPropertyName("Origin")]
    public string Origin { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    [JsonPropertyName("CreatedAt")]
    public string CreatedAt { get; init; } = "";
}

/// <summary>What happened to one address when creating or deleting suppressions.</summary>
public sealed class SuppressionResult
{
    /// <summary>The address.</summary>
    [JsonPropertyName("EmailAddress")]
    public string EmailAddress { get; init; } = "";

    /// <summary><c>Suppressed</c>, <c>Deleted</c> or <c>Failed</c>.</summary>
    [JsonPropertyName("Status")]
    public string Status { get; init; } = "";

    /// <summary>Why it failed.</summary>
    [JsonPropertyName("Message")]
    public string? Message { get; init; }
}
