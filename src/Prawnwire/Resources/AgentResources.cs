using System.Text.Json;

namespace Prawnwire;

/// <summary>
/// Mailboxes for AI agents and test runners. Needs the <c>agent_mailboxes</c> scope, or <c>agent_mailboxes:all</c> to
/// use mailboxes other keys created.
/// </summary>
public sealed class AgentMailboxesResource
{
    private readonly Transport _transport;

    internal AgentMailboxesResource(Transport transport)
    {
        _transport = transport;
        Messages = new AgentMessagesResource(transport);
        Threads = new AgentThreadsResource(transport);
    }

    /// <summary>The mail in a mailbox.</summary>
    public AgentMessagesResource Messages { get; }

    /// <summary>The conversations in a mailbox.</summary>
    public AgentThreadsResource Threads { get; }

    internal static string Path(string address) => "/agent-mailboxes/" + Transport.Segment(address);

    /// <summary>
    /// Creates a mailbox. Its status is <c>ready</c>, or <c>creating</c> when the mail server needs more than about 20
    /// seconds: call <see cref="GetAsync"/> until it is ready.
    /// </summary>
    public Task<CreatedAgentMailbox> CreateAsync(CreateAgentMailboxRequest mailbox, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<CreatedAgentMailbox>("/agent-mailboxes", mailbox, cancellationToken);

    /// <summary>The mailboxes the key may use, newest first.</summary>
    public Task<AgentMailboxPage> ListAsync(CursorPageRequest? page = null, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentMailboxPage>(
            "/agent-mailboxes" + Transport.Query(("limit", page?.Limit), ("cursor", page?.Cursor)), cancellationToken);

    /// <summary>One mailbox.</summary>
    public Task<AgentMailbox> GetAsync(string address, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentMailbox>(Path(address), cancellationToken);

    /// <summary>Renames a mailbox, or gives a throwaway mailbox a new expiry.</summary>
    public Task<AgentMailbox> UpdateAsync(
        string address, UpdateAgentMailboxRequest changes, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<AgentMailbox>(HttpMethod.Patch, Path(address), changes, cancellationToken);

    /// <summary>Queues the deletion of a mailbox and its mail. Its mailbox keys stop working at once.</summary>
    public Task<AgentMailbox> DeleteAsync(string address, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<AgentMailbox>(HttpMethod.Delete, Path(address), null, cancellationToken);

    /// <summary>Makes a key that opens only this mailbox. The key is shown once.</summary>
    public Task<MailboxKey> CreateKeyAsync(
        string address, MailboxKeyOptions? options = null, CancellationToken cancellationToken = default) =>
        // The API refuses this call without a JSON body, so there is always one.
        _transport.PostAsync<MailboxKey>(Path(address) + "/keys", options ?? new MailboxKeyOptions(), cancellationToken);

    /// <summary>The caps, pause switch and allow and block lists.</summary>
    public Task<AgentPolicy> GetPolicyAsync(string address, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentPolicy>(Path(address) + "/policy", cancellationToken);

    /// <summary>Changes the caps, the loop guard setting or the pause switch.</summary>
    public Task<AgentPolicy> UpdatePolicyAsync(
        string address, UpdateAgentPolicyRequest changes, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<AgentPolicy>(HttpMethod.Patch, Path(address) + "/policy", changes, cancellationToken);

    /// <summary>Replaces the allow and block lists you pass.</summary>
    public Task<AgentPolicy> ReplaceRulesAsync(
        string address, ReplaceRulesRequest rules, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<AgentPolicy>(HttpMethod.Put, Path(address) + "/rules", rules, cancellationToken);
}

/// <summary>Read a mailbox's mail, and send from it.</summary>
public sealed class AgentMessagesResource
{
    private readonly Transport _transport;

    internal AgentMessagesResource(Transport transport) => _transport = transport;

    private static string Path(string address) => AgentMailboxesResource.Path(address) + "/messages";

    private static string Path(string address, string id) => Path(address) + "/" + Transport.Segment(id);

    /// <summary>What arrived in the Inbox and Junk folders, newest arrival first.</summary>
    public Task<AgentMessagePage> ListAsync(
        string address, ListAgentMessagesRequest? request = null, CancellationToken cancellationToken = default)
    {
        request ??= new ListAgentMessagesRequest();
        var query = Transport.Query(
            ("since", request.Since), ("to", request.To), ("from", request.From), ("subject", request.Subject),
            ("limit", request.Limit), ("cursor", request.Cursor));
        return _transport.GetAsync<AgentMessagePage>(Path(address) + query, cancellationToken);
    }

    /// <summary>One message with its text, HTML, links and attachments.</summary>
    public Task<AgentMessage> GetAsync(string address, string id, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentMessage>(Path(address, id), cancellationToken);

    /// <summary>
    /// Sends from a kept mailbox, or answers a message with <see cref="SendAgentMessageRequest.ReplyToMessageId"/>.
    /// </summary>
    /// <exception cref="PrawnwireException">
    /// With a code such as <c>daily_cap</c>, <c>thread_cap</c>, <c>paused</c> or <c>recipient_blocked</c>.
    /// </exception>
    public Task<AgentSendResult> SendAsync(
        string address, SendAgentMessageRequest message, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<AgentSendResult>(Path(address), message, cancellationToken);

    /// <summary>An attachment's bytes, type and file name. Attachments over 25 MB are refused.</summary>
    public Task<AttachmentDownload> DownloadAttachmentAsync(
        string address, string id, string attachmentId, CancellationToken cancellationToken = default) =>
        _transport.DownloadAsync(Path(address, id) + "/attachments/" + Transport.Segment(attachmentId), cancellationToken);

    /// <summary>Moves a message. The answer carries its new id.</summary>
    /// <param name="address">The mailbox.</param>
    /// <param name="id">The message.</param>
    /// <param name="folder"><c>inbox</c>, <c>archive</c>, <c>trash</c> or <c>junk</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<MovedMessage> MoveAsync(string address, string id, string folder, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<MovedMessage>(Path(address, id) + "/move", new { folder }, cancellationToken);

    /// <summary>Adds and removes labels in one call.</summary>
    public Task<LabelledMessage> SetLabelsAsync(
        string address, string id, LabelChanges changes, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<LabelledMessage>(Path(address, id) + "/labels", changes, cancellationToken);
}

/// <summary>Conversations in a mailbox, sent mail included.</summary>
public sealed class AgentThreadsResource
{
    private readonly Transport _transport;

    internal AgentThreadsResource(Transport transport) => _transport = transport;

    /// <summary>Threads, newest activity first.</summary>
    public Task<AgentThreadPage> ListAsync(
        string address, CursorPageRequest? page = null, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentThreadPage>(
            AgentMailboxesResource.Path(address) + "/threads" + Transport.Query(("limit", page?.Limit), ("cursor", page?.Cursor)),
            cancellationToken);

    /// <summary>One thread with its messages, oldest first.</summary>
    public Task<AgentThread> GetAsync(string address, string threadId, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentThread>(
            AgentMailboxesResource.Path(address) + "/threads/" + Transport.Segment(threadId), cancellationToken);
}

/// <summary>Webhook endpoints that hear about agent mailbox events. Needs the <c>agent_mailboxes</c> scope.</summary>
public sealed class AgentWebhooksResource
{
    private readonly Transport _transport;

    internal AgentWebhooksResource(Transport transport) => _transport = transport;

    private static string Path(string id) => "/agent-webhooks/" + Transport.Segment(id);

    /// <summary>Adds an endpoint. The <see cref="CreatedAgentWebhook.Secret"/> is in this answer only.</summary>
    public Task<CreatedAgentWebhook> CreateAsync(
        CreateAgentWebhookRequest endpoint, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<CreatedAgentWebhook>("/agent-webhooks", endpoint, cancellationToken);

    /// <summary>The endpoints this key may see.</summary>
    public async Task<IReadOnlyList<AgentWebhook>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<AgentWebhook[]>(HttpMethod.Get, "/agent-webhooks", null, cancellationToken).ConfigureAwait(false);

    /// <summary>One endpoint.</summary>
    public Task<AgentWebhook> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<AgentWebhook>(Path(id), cancellationToken);

    /// <summary>Deletes an endpoint with its delivery log.</summary>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<JsonElement>(HttpMethod.Delete, Path(id), null, cancellationToken);

    /// <summary>An endpoint's deliveries, newest first.</summary>
    public Task<WebhookDeliveryPage> DeliveriesAsync(
        string id, ListDeliveriesRequest? page = null, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<WebhookDeliveryPage>(
            Path(id) + "/deliveries" + Transport.Query(("limit", page?.Limit), ("offset", page?.Offset)), cancellationToken);

    /// <summary>Queues a <c>webhook.test</c> delivery.</summary>
    public Task<WebhookDelivery> TestAsync(string id, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<WebhookDelivery>(Path(id) + "/test", null, cancellationToken);

    /// <summary>Queues the same event for delivery again.</summary>
    public Task<WebhookDelivery> ResendAsync(string id, string deliveryId, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<WebhookDelivery>(
            Path(id) + "/deliveries/" + Transport.Segment(deliveryId) + "/resend", null, cancellationToken);
}
