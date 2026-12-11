using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Prawnwire;

/// <summary>A mailbox for an AI agent or a test runner.</summary>
public class AgentMailbox
{
    /// <summary>The mailbox address.</summary>
    public string Address { get; init; } = "";

    /// <summary>Its name.</summary>
    public string Name { get; init; } = "";

    /// <summary><c>kept</c> or <c>throwaway</c>.</summary>
    public string Kind { get; init; } = "";

    /// <summary><c>creating</c>, <c>ready</c>, <c>deleting</c> or <c>failed</c>.</summary>
    public string Status { get; init; } = "";

    /// <summary>Whether sending is switched off.</summary>
    public bool Paused { get; init; }

    /// <summary>When a throwaway mailbox is deleted; <see langword="null"/> for a kept one.</summary>
    public string? ExpiresAt { get; init; }

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";
}

/// <summary>The mailbox just created.</summary>
public sealed class CreatedAgentMailbox : AgentMailbox
{
    /// <summary>
    /// Set only when a key was asked for. Its value is <see langword="null"/> when the key could not be made.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Optional<MailboxKey?> MailboxKey { get; init; }
}

/// <summary>A <c>pwmk_</c> key that opens one mailbox.</summary>
public sealed class MailboxKey
{
    /// <summary>The key's id.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key itself. It is shown once.</summary>
    public string Key { get; init; } = "";

    /// <summary><c>read</c>, <c>draft</c> or <c>act</c>.</summary>
    public string Access { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string ExpiresAt { get; init; } = "";
}

/// <summary>What a new mailbox key may do and for how long.</summary>
public sealed class MailboxKeyOptions
{
    /// <summary><c>read</c> (the default), <c>draft</c> or <c>act</c>.</summary>
    public string? Access { get; init; }

    /// <summary>1 to 365. The API defaults to 7.</summary>
    public int? Days { get; init; }

    /// <summary>1 to 60 characters.</summary>
    public string? Name { get; init; }
}

/// <summary>A new mailbox.</summary>
public sealed class CreateAgentMailboxRequest
{
    /// <summary>The part before the <c>@</c>.</summary>
    public required string LocalPart { get; init; }

    /// <summary>A verified, hosted domain of the organization.</summary>
    public required string Domain { get; init; }

    /// <summary>1 to 60 characters.</summary>
    public required string Name { get; init; }

    /// <summary><c>kept</c> or <c>throwaway</c>.</summary>
    public required string Kind { get; init; }

    /// <summary>Throwaway only: seconds until deletion, 600 to 604,800.</summary>
    public int? ExpiresIn { get; init; }

    /// <summary>Also make a mailbox key.</summary>
    public MailboxKeyOptions? MailboxKey { get; init; }
}

/// <summary>Changes to a mailbox. Unset properties stay as they are.</summary>
public sealed class UpdateAgentMailboxRequest
{
    /// <summary>A new name.</summary>
    public string? Name { get; init; }

    /// <summary>Throwaway only: seconds from now until deletion.</summary>
    public int? ExpiresIn { get; init; }
}

/// <summary>A page request for mailboxes or threads.</summary>
public sealed class CursorPageRequest
{
    /// <summary>Page size, 1 to 100.</summary>
    public int? Limit { get; init; }

    /// <summary>The <c>NextCursor</c> of the previous page.</summary>
    public string? Cursor { get; init; }
}

/// <summary>A page of mailboxes, newest first.</summary>
public sealed class AgentMailboxPage
{
    /// <summary>The mailboxes.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<AgentMailbox> Mailboxes { get; init; } = [];

    /// <summary><see langword="null"/> on the last page.</summary>
    public string? NextCursor { get; init; }
}

/// <summary>A mailbox's caps, pause switch and rules.</summary>
public sealed class AgentPolicy
{
    /// <summary>True for a kept mailbox.</summary>
    public bool CanSend { get; init; }

    /// <summary>Whether sending is switched off.</summary>
    public bool Paused { get; init; }

    /// <summary>Messages it may send in one UTC day.</summary>
    public int SendDailyCap { get; init; }

    /// <summary>Messages sent today.</summary>
    public int SentToday { get; init; }

    /// <summary>Replies it may send in one thread.</summary>
    public int ThreadReplyCap { get; init; }

    /// <summary>Whether it answers automated mail.</summary>
    public bool ReplyToAutomated { get; init; }

    /// <summary>Allow and block lists.</summary>
    public AgentRules Rules { get; init; } = new();
}

/// <summary>A mailbox's allow and block lists.</summary>
public sealed class AgentRules
{
    /// <summary>Rules for mail coming in.</summary>
    public RuleLists Inbound { get; init; } = new();

    /// <summary>Rules for mail going out.</summary>
    public RuleLists Outbound { get; init; } = new();
}

/// <summary>Addresses and domains. A domain covers its subdomains.</summary>
public sealed class RuleLists
{
    /// <summary>Allowed.</summary>
    public IReadOnlyList<string> Allow { get; init; } = [];

    /// <summary>Blocked.</summary>
    public IReadOnlyList<string> Block { get; init; } = [];
}

/// <summary>Changes to a mailbox's policy. Unset properties stay as they are.</summary>
public sealed class UpdateAgentPolicyRequest
{
    /// <summary>1 to 10,000.</summary>
    public int? SendDailyCap { get; init; }

    /// <summary>1 to 1,000.</summary>
    public int? ThreadReplyCap { get; init; }

    /// <summary>Whether it answers automated mail.</summary>
    public bool? ReplyToAutomated { get; init; }

    /// <summary>The pause switch of a kept mailbox.</summary>
    public bool? Paused { get; init; }
}

/// <summary>The lists to replace. A list left unset is kept; an empty one clears it.</summary>
public sealed class ReplaceRulesRequest
{
    /// <summary>Rules for mail coming in.</summary>
    public RuleListsUpdate? Inbound { get; init; }

    /// <summary>Rules for mail going out.</summary>
    public RuleListsUpdate? Outbound { get; init; }
}

/// <summary>Up to 200 addresses or domains in each list.</summary>
public sealed class RuleListsUpdate
{
    /// <summary>Allowed.</summary>
    public IReadOnlyList<string>? Allow { get; init; }

    /// <summary>Blocked.</summary>
    public IReadOnlyList<string>? Block { get; init; }
}

/// <summary>An address on a mailbox message.</summary>
public sealed class AgentAddress
{
    /// <summary>The display name.</summary>
    public string? Name { get; init; }

    /// <summary>The address.</summary>
    public string Address { get; init; } = "";
}

/// <summary>Filters for <see cref="AgentMessagesResource.ListAsync"/>.</summary>
public sealed class ListAgentMessagesRequest
{
    /// <summary>Only mail that arrived at or after this.</summary>
    public PrawnwireDate? Since { get; init; }

    /// <summary>Part of a recipient.</summary>
    public string? To { get; init; }

    /// <summary>Part of the sender.</summary>
    public string? From { get; init; }

    /// <summary>Part of the subject.</summary>
    public string? Subject { get; init; }

    /// <summary>Page size, 1 to 100. The API defaults to 20.</summary>
    public int? Limit { get; init; }

    /// <summary>The <c>NextCursor</c> of the previous page.</summary>
    public string? Cursor { get; init; }
}

/// <summary>A message in a mailbox.</summary>
public class AgentMessageSummary
{
    /// <summary>Opaque. Moving the message gives it a new one.</summary>
    public string Id { get; init; } = "";

    /// <summary>The conversation it belongs to.</summary>
    public string? ThreadId { get; init; }

    /// <summary><c>inbox</c>, <c>junk</c>, <c>sent</c>, <c>archive</c> or <c>trash</c>.</summary>
    public string Folder { get; init; } = "";

    /// <summary>Senders.</summary>
    public IReadOnlyList<AgentAddress> From { get; init; } = [];

    /// <summary>Recipients.</summary>
    public IReadOnlyList<AgentAddress> To { get; init; } = [];

    /// <summary>The subject.</summary>
    public string Subject { get; init; } = "";

    /// <summary>The message's own Date header.</summary>
    public string Date { get; init; } = "";

    /// <summary>When it arrived.</summary>
    public string ReceivedAt { get; init; } = "";

    /// <summary>The start of the text.</summary>
    public string Snippet { get; init; } = "";

    /// <summary>Labels.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];
}

/// <summary>A message in full.</summary>
public sealed class AgentMessage : AgentMessageSummary
{
    /// <summary>Copy recipients.</summary>
    public IReadOnlyList<AgentAddress> Cc { get; init; } = [];

    /// <summary>The plain text.</summary>
    public string Text { get; init; } = "";

    /// <summary>The HTML, when there is one.</summary>
    public string? Html { get; init; }

    /// <summary>Every web link in the message, each once.</summary>
    public IReadOnlyList<AgentLink> Links { get; init; } = [];

    /// <summary>Attached files.</summary>
    public IReadOnlyList<AgentAttachment> Attachments { get; init; } = [];
}

/// <summary>A link in a message.</summary>
public sealed class AgentLink
{
    /// <summary>The address linked to.</summary>
    public string Url { get; init; } = "";

    /// <summary>The link text.</summary>
    public string Text { get; init; } = "";
}

/// <summary>A file attached to a mailbox message.</summary>
public sealed class AgentAttachment
{
    /// <summary>Pass it to <see cref="AgentMessagesResource.DownloadAttachmentAsync"/>.</summary>
    public string Id { get; init; } = "";

    /// <summary>The file name.</summary>
    public string Filename { get; init; } = "";

    /// <summary>The MIME type.</summary>
    public string ContentType { get; init; } = "";

    /// <summary>Size in bytes.</summary>
    public long Size { get; init; }
}

/// <summary>A page of messages, newest arrival first.</summary>
public sealed class AgentMessagePage
{
    /// <summary>The messages.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<AgentMessageSummary> Messages { get; init; } = [];

    /// <summary><see langword="null"/> on the last page.</summary>
    public string? NextCursor { get; init; }
}

/// <summary>A message to send from a kept mailbox.</summary>
public sealed class SendAgentMessageRequest
{
    /// <summary>Recipients. May be left out of a reply.</summary>
    public AgentRecipients? To { get; init; }

    /// <summary>Copy recipients.</summary>
    public AgentRecipients? Cc { get; init; }

    /// <summary>Blind copy recipients.</summary>
    public AgentRecipients? Bcc { get; init; }

    /// <summary>Required for a new message.</summary>
    public string? Subject { get; init; }

    /// <summary>The plain text.</summary>
    public string? Text { get; init; }

    /// <summary>The HTML.</summary>
    public string? Html { get; init; }

    /// <summary>The id of a message in this mailbox to answer. It is not a Reply-To header.</summary>
    [JsonPropertyName("reply_to")]
    public string? ReplyToMessageId { get; init; }
}

/// <summary>
/// A recipient: assign an address string, or create one with a display name.
/// </summary>
[JsonConverter(typeof(AgentRecipientConverter))]
public sealed class AgentRecipient
{
    /// <summary>The address.</summary>
    public required string Address { get; init; }

    /// <summary>The display name.</summary>
    public string? Name { get; init; }

    private bool IsBare { get; init; }

    /// <summary>An address alone, sent as a plain string.</summary>
    /// <param name="address">The address.</param>
    [return: NotNullIfNotNull(nameof(address))]
    public static implicit operator AgentRecipient?(string? address) =>
        address is null ? null : new AgentRecipient { Address = address, IsBare = true };

    private sealed class AgentRecipientConverter : JsonConverter<AgentRecipient>
    {
        public override AgentRecipient Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException("Recipients are only sent.");

        public override void Write(Utf8JsonWriter writer, AgentRecipient value, JsonSerializerOptions options)
        {
            if (value.IsBare)
            {
                writer.WriteStringValue(value.Address);
                return;
            }

            writer.WriteStartObject();
            writer.WriteString("name", value.Name);
            writer.WriteString("address", value.Address);
            writer.WriteEndObject();
        }
    }
}

/// <summary>
/// One recipient or several. Assign a string, an <see cref="AgentRecipient"/>, an array or a collection expression.
/// </summary>
public sealed class AgentRecipients : IEnumerable<AgentRecipient>
{
    private readonly List<AgentRecipient> _recipients = [];

    /// <summary>Creates an empty list.</summary>
    public AgentRecipients()
    {
    }

    private AgentRecipients(IEnumerable<AgentRecipient> recipients) => _recipients.AddRange(recipients);

    /// <summary>Adds a recipient.</summary>
    /// <param name="recipient">An address string or an <see cref="AgentRecipient"/>.</param>
    public void Add(AgentRecipient recipient) => _recipients.Add(recipient);

    /// <summary>One address.</summary>
    /// <param name="address">The address.</param>
    [return: NotNullIfNotNull(nameof(address))]
    public static implicit operator AgentRecipients?(string? address) =>
        address is null ? null : new AgentRecipients([address!]);

    /// <summary>One recipient.</summary>
    /// <param name="recipient">The recipient.</param>
    [return: NotNullIfNotNull(nameof(recipient))]
    public static implicit operator AgentRecipients?(AgentRecipient? recipient) =>
        recipient is null ? null : new AgentRecipients([recipient]);

    /// <summary>Several addresses.</summary>
    /// <param name="addresses">The addresses.</param>
    [return: NotNullIfNotNull(nameof(addresses))]
    public static implicit operator AgentRecipients?(string[]? addresses) =>
        addresses is null ? null : new AgentRecipients(addresses.Select(address => (AgentRecipient)address!));

    /// <summary>Several recipients.</summary>
    /// <param name="recipients">The recipients.</param>
    [return: NotNullIfNotNull(nameof(recipients))]
    public static implicit operator AgentRecipients?(AgentRecipient[]? recipients) =>
        recipients is null ? null : new AgentRecipients(recipients);

    /// <inheritdoc />
    public IEnumerator<AgentRecipient> GetEnumerator() => _recipients.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The answer to a message accepted for delivery, which is not the same as delivered.</summary>
public sealed class AgentSendResult
{
    /// <summary>The Message-ID header. Delivery events name the message by it.</summary>
    public string MessageId { get; init; } = "";

    /// <summary>The conversation key.</summary>
    public string ThreadKey { get; init; } = "";

    /// <summary>Every recipient, Cc and Bcc included.</summary>
    public IReadOnlyList<string> To { get; init; } = [];
}

/// <summary>The bytes of an attachment.</summary>
public sealed class AttachmentDownload
{
    /// <summary>The file's bytes.</summary>
    public byte[] Content { get; init; } = [];

    /// <summary>The MIME type.</summary>
    public string? ContentType { get; init; }

    /// <summary>The file name.</summary>
    public string? Filename { get; init; }
}

/// <summary>A moved message.</summary>
public sealed class MovedMessage
{
    /// <summary>The message's new id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Where it is now.</summary>
    public string Folder { get; init; } = "";
}

/// <summary>Labels to add and remove, up to 20 each.</summary>
public sealed class LabelChanges
{
    /// <summary>Labels to add.</summary>
    public IReadOnlyList<string>? Add { get; init; }

    /// <summary>Labels to remove.</summary>
    public IReadOnlyList<string>? Remove { get; init; }
}

/// <summary>A message's labels after a change.</summary>
public sealed class LabelledMessage
{
    /// <summary>The message id.</summary>
    public string Id { get; init; } = "";

    /// <summary>All its labels.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];
}

/// <summary>A conversation.</summary>
public class AgentThreadInfo
{
    /// <summary>Opaque conversation key.</summary>
    public string Id { get; init; } = "";

    /// <summary>The subject.</summary>
    public string Subject { get; init; } = "";

    /// <summary>Who takes part.</summary>
    public IReadOnlyList<AgentAddress> Participants { get; init; } = [];

    /// <summary>Messages in it.</summary>
    public int MessageCount { get; init; }

    /// <summary>ISO 8601.</summary>
    public string LastMessageAt { get; init; } = "";

    /// <summary>Labels.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];
}

/// <summary>A conversation in a listing.</summary>
public sealed class AgentThreadSummary : AgentThreadInfo
{
    /// <summary>The start of the latest text.</summary>
    public string Snippet { get; init; } = "";
}

/// <summary>A conversation with its messages.</summary>
public sealed class AgentThread : AgentThreadInfo
{
    /// <summary>Oldest first.</summary>
    public IReadOnlyList<AgentMessageSummary> Messages { get; init; } = [];
}

/// <summary>A page of conversations, newest activity first.</summary>
public sealed class AgentThreadPage
{
    /// <summary>The conversations.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<AgentThreadSummary> Threads { get; init; } = [];

    /// <summary><see langword="null"/> on the last page.</summary>
    public string? NextCursor { get; init; }
}

/// <summary>A webhook endpoint to add for agent mailbox events.</summary>
public sealed class CreateAgentWebhookRequest
{
    /// <summary>A public https address.</summary>
    public required string Url { get; init; }

    /// <summary>
    /// <c>agent.message.received</c>, <c>agent.message.delivered</c>, <c>agent.message.bounced</c> or
    /// <c>agent.message.complaint</c>.
    /// </summary>
    public required IReadOnlyList<string> Events { get; init; }

    /// <summary>Up to 200 characters.</summary>
    public string? Description { get; init; }
}

/// <summary>A webhook endpoint for agent mailbox events.</summary>
public class AgentWebhook
{
    /// <summary>The endpoint id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Where deliveries go.</summary>
    public string Url { get; init; } = "";

    /// <summary>Your note.</summary>
    public string? Description { get; init; }

    /// <summary>The events it hears.</summary>
    public IReadOnlyList<string> Events { get; init; } = [];

    /// <summary><c>own</c> (mailboxes the creating key made) or <c>all</c>.</summary>
    public string Mailboxes { get; init; } = "";

    /// <summary>Whether it receives deliveries.</summary>
    public bool Enabled { get; init; }

    /// <summary>Why it was turned off.</summary>
    public string? DisabledReason { get; init; }

    /// <summary>The last four characters of the secret.</summary>
    public string SecretHint { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";
}

/// <summary>The endpoint just created.</summary>
public sealed class CreatedAgentWebhook : AgentWebhook
{
    /// <summary>The <c>whsec_</c> signing secret. It is shown once.</summary>
    public string Secret { get; init; } = "";
}

/// <summary>A page request for deliveries.</summary>
public sealed class ListDeliveriesRequest
{
    /// <summary>Page size, 1 to 100. The API defaults to 25.</summary>
    public int? Limit { get; init; }

    /// <summary>Deliveries to skip.</summary>
    public int? Offset { get; init; }
}

/// <summary>The delivery of one event to an endpoint.</summary>
public sealed class WebhookDelivery
{
    /// <summary>The delivery id.</summary>
    public string Id { get; init; } = "";

    /// <summary>The event type, or <c>webhook.test</c>.</summary>
    public string Event { get; init; } = "";

    /// <summary><c>pending</c>, <c>delivered</c> or <c>failed</c>.</summary>
    public string Status { get; init; } = "";

    /// <summary>Attempts so far.</summary>
    public int Attempts { get; init; }

    /// <summary>The HTTP status your server answered with last.</summary>
    public int? LastStatus { get; init; }

    /// <summary>Such as <c>timeout</c>.</summary>
    public string? LastError { get; init; }

    /// <summary>ISO 8601.</summary>
    public string? LastAttemptAt { get; init; }

    /// <summary>ISO 8601.</summary>
    public string? NextAttemptAt { get; init; }

    /// <summary>ISO 8601.</summary>
    public string? DeliveredAt { get; init; }

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";
}

/// <summary>A page of deliveries, newest first.</summary>
public sealed class WebhookDeliveryPage
{
    /// <summary>The deliveries.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<WebhookDelivery> Deliveries { get; init; } = [];

    /// <summary>How many there are in all.</summary>
    public int Total { get; init; }
}
