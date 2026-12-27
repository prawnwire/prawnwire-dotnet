namespace Prawnwire;

/// <summary>Sending, and reading message activity.</summary>
public sealed class EmailsResource
{
    private readonly Transport _transport;

    internal EmailsResource(Transport transport) => _transport = transport;

    /// <summary>Sends one message. Returns when the API has accepted it. Needs the <c>email:send</c> scope.</summary>
    /// <exception cref="PrawnwireException">The API refused the message, or the request failed.</exception>
    public Task<SendEmailResult> SendAsync(SendEmailRequest message, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<SendEmailResult>("/email", message, cancellationToken);

    /// <summary>
    /// Sends up to 500 messages in one request and returns one result per message, in order. A refused message does not
    /// throw: check <see cref="BatchResult.Ok"/>. Needs the <c>email:send</c> scope.
    /// </summary>
    /// <exception cref="PrawnwireException">The whole request failed.</exception>
    public async Task<IReadOnlyList<BatchResult>> SendBatchAsync(
        IEnumerable<SendEmailRequest> messages, CancellationToken cancellationToken = default) =>
        await _transport.PostAsync<BatchResult[]>("/email/batch", messages.ToArray(), cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Sends one message with a template. Needs the <c>email:send</c> scope. A model that lacks a value the template
    /// needs is refused with code 1120.
    /// </summary>
    /// <exception cref="PrawnwireException">The API refused the message, or the request failed.</exception>
    public Task<SendEmailResult> SendWithTemplateAsync(
        SendWithTemplateRequest message, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<SendEmailResult>("/email/withTemplate", message, cancellationToken);

    /// <summary>
    /// Sends up to 500 template messages in one request and returns one result per message, in order, like
    /// <see cref="SendBatchAsync"/>. Needs the <c>email:send</c> scope.
    /// </summary>
    /// <exception cref="PrawnwireException">The whole request failed.</exception>
    public async Task<IReadOnlyList<BatchResult>> SendBatchWithTemplatesAsync(
        IEnumerable<SendWithTemplateRequest> messages, CancellationToken cancellationToken = default) =>
        await _transport.PostAsync<BatchResult[]>(
            "/email/batchWithTemplates", new Dictionary<string, object> { ["Messages"] = messages.ToArray() },
            cancellationToken).ConfigureAwait(false);

    /// <summary>Lists sent and queued messages, newest first. Needs the <c>email:read</c> scope.</summary>
    public Task<EmailList> ListAsync(ListEmailsRequest? request = null, CancellationToken cancellationToken = default)
    {
        request ??= new ListEmailsRequest();
        var query = Transport.Query(
            ("count", request.Count), ("offset", request.Offset), ("status", request.Status),
            ("recipient", request.Recipient), ("fromemail", request.FromEmail), ("tag", request.Tag),
            ("subject", request.Subject), ("fromdate", request.FromDate), ("todate", request.ToDate),
            ("messagestream", request.MessageStream));
        return _transport.GetAsync<EmailList>("/messages/outbound" + query, cancellationToken);
    }

    /// <summary>One message with its bodies and delivery events. Needs the <c>email:read</c> scope.</summary>
    /// <exception cref="PrawnwireException">With code 701 when there is no such message.</exception>
    public Task<EmailDetails> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _transport.GetAsync<EmailDetails>($"/messages/outbound/{Transport.Segment(id)}/details", cancellationToken);
}

/// <summary>Addresses the organization will not send to.</summary>
public sealed partial class SuppressionsResource
{
    private readonly Transport _transport;

    internal SuppressionsResource(Transport transport) => _transport = transport;

    /// <summary>Every suppressed address that matches. Needs the <c>email:read</c> scope.</summary>
    public async Task<IReadOnlyList<Suppression>> ListAsync(
        ListSuppressionsRequest? request = null, CancellationToken cancellationToken = default)
    {
        request ??= new ListSuppressionsRequest();
        var query = Transport.Query(
            ("SuppressionReason", request.Reason), ("Origin", request.Origin), ("fromdate", request.FromDate),
            ("todate", request.ToDate), ("EmailAddress", request.EmailAddress));
        var answer = await _transport.GetAsync<Envelope<Suppression>>(
            "/message-streams/outbound/suppressions/dump" + query, cancellationToken).ConfigureAwait(false);
        return answer.Suppressions;
    }

    /// <summary>Suppresses one address. Needs the <c>email:send</c> scope.</summary>
    public Task<IReadOnlyList<SuppressionResult>> CreateAsync(string address, CancellationToken cancellationToken = default) =>
        CreateAsync([address], cancellationToken);

    /// <summary>Suppresses up to 50 addresses. Needs the <c>email:send</c> scope.</summary>
    public Task<IReadOnlyList<SuppressionResult>> CreateAsync(
        IEnumerable<string> addresses, CancellationToken cancellationToken = default) =>
        ChangeAsync("/message-streams/outbound/suppressions", addresses, cancellationToken);

    /// <summary>Reactivates one address. Needs the <c>email:send</c> scope.</summary>
    public Task<IReadOnlyList<SuppressionResult>> DeleteAsync(string address, CancellationToken cancellationToken = default) =>
        DeleteAsync([address], cancellationToken);

    /// <summary>Reactivates up to 50 addresses. Needs the <c>email:send</c> scope.</summary>
    public Task<IReadOnlyList<SuppressionResult>> DeleteAsync(
        IEnumerable<string> addresses, CancellationToken cancellationToken = default) =>
        ChangeAsync("/message-streams/outbound/suppressions/delete", addresses, cancellationToken);

    private async Task<IReadOnlyList<SuppressionResult>> ChangeAsync(
        string path, IEnumerable<string> addresses, CancellationToken cancellationToken)
    {
        // A dictionary key is sent as written, which keeps the send API's PascalCase.
        var body = new Dictionary<string, object>
        {
            ["Suppressions"] = addresses.Select(address => new Dictionary<string, string> { ["EmailAddress"] = address }).ToArray(),
        };
        var answer = await _transport.PostAsync<Envelope<SuppressionResult>>(path, body, cancellationToken).ConfigureAwait(false);
        return answer.Suppressions;
    }

    private sealed class Envelope<T>
    {
        [System.Text.Json.Serialization.JsonRequired, System.Text.Json.Serialization.JsonPropertyName("Suppressions")]
        public IReadOnlyList<T> Suppressions { get; init; } = [];
    }
}
