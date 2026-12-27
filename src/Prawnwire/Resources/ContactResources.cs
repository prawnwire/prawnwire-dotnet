namespace Prawnwire;

/// <summary>Newsletter contacts. Needs an organization with Newsletters turned on.</summary>
public sealed partial class ContactsResource
{
    private readonly Transport _transport;

    internal ContactsResource(Transport transport) => _transport = transport;

    /// <summary>Creates a contact or updates the one with that address. Needs <c>contacts:write</c>.</summary>
    public Task<UpsertContactResult> UpsertAsync(UpsertContactRequest contact, CancellationToken cancellationToken = default) =>
        _transport.PostAsync<UpsertContactResult>("/contacts", contact, cancellationToken);

    /// <summary>Lists contacts, or looks one up by email. Needs <c>contacts:read</c>.</summary>
    public Task<ContactPage> ListAsync(ListContactsRequest? request = null, CancellationToken cancellationToken = default)
    {
        request ??= new ListContactsRequest();
        var query = Transport.Query(
            ("email", request.Email), ("user_id", request.UserId), ("limit", request.Limit), ("offset", request.Offset), ("status", request.Status),
            ("tag", request.Tag));
        return _transport.GetAsync<ContactPage>("/contacts" + query, cancellationToken);
    }

    /// <summary>The newest subscribers or the most recent leavers. Needs <c>contacts:read</c>.</summary>
    /// <param name="eventName"><c>subscribed</c> or <c>unsubscribed</c>.</param>
    /// <param name="limit">1 to 100. The API defaults to 25.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<IReadOnlyList<Contact>> RecentAsync(
        string eventName, int? limit = null, CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<Contact[]>(
            HttpMethod.Get, "/contacts/recent" + Transport.Query(("event", eventName), ("limit", limit)), null,
            cancellationToken).ConfigureAwait(false);

    /// <summary>One contact. Needs <c>contacts:read</c>.</summary>
    public Task<Contact> GetAsync(string contactId, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Contact>(HttpMethod.Get, $"/contacts/{Transport.Segment(contactId)}", null, cancellationToken);

    /// <summary>Adds a tag to a contact. Needs <c>contacts:write</c>.</summary>
    public Task<Contact> AddTagAsync(string email, string tag, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Contact>(HttpMethod.Post, "/contacts/tags", new { email, tag }, cancellationToken);

    /// <summary>Adds a tag to the contact with this user id. Needs <c>contacts:write</c>.</summary>
    public Task<Contact> AddTagByUserIdAsync(string userId, string tag, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Contact>(HttpMethod.Post, "/contacts/tags", new { user_id = userId, tag }, cancellationToken);

    /// <summary>Removes a tag from the contact with this user id. Needs <c>contacts:write</c>.</summary>
    public Task<Contact> RemoveTagByUserIdAsync(string userId, string tag, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Contact>(HttpMethod.Post, "/contacts/tags/remove", new { user_id = userId, tag }, cancellationToken);

    /// <summary>Removes a tag from a contact. Needs <c>contacts:write</c>.</summary>
    public Task<Contact> RemoveTagAsync(string email, string tag, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Contact>(HttpMethod.Post, "/contacts/tags/remove", new { email, tag }, cancellationToken);
}

/// <summary>Newsletter contact lists.</summary>
public sealed partial class ListsResource
{
    private readonly Transport _transport;

    internal ListsResource(Transport transport) => _transport = transport;

    /// <summary>Lists the lists. Needs <c>contacts:read</c>.</summary>
    public async Task<IReadOnlyList<ContactList>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<ContactList[]>(HttpMethod.Get, "/lists", null, cancellationToken).ConfigureAwait(false);
}

/// <summary>Newsletter contact fields.</summary>
public sealed partial class FieldsResource
{
    private readonly Transport _transport;

    internal FieldsResource(Transport transport) => _transport = transport;

    /// <summary>Lists the fields. Needs <c>contacts:read</c>.</summary>
    public async Task<IReadOnlyList<ContactField>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<ContactField[]>(HttpMethod.Get, "/fields", null, cancellationToken).ConfigureAwait(false);
}

/// <summary>Newsletter contact tags.</summary>
public sealed class TagsResource
{
    private readonly Transport _transport;

    internal TagsResource(Transport transport) => _transport = transport;

    /// <summary>Lists every tag in use with its count. Needs <c>contacts:read</c>.</summary>
    public async Task<IReadOnlyList<TagCount>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<TagCount[]>(HttpMethod.Get, "/tags", null, cancellationToken).ConfigureAwait(false);
}

/// <summary>Webhook endpoints for Newsletters events. Needs <c>contacts:write</c>.</summary>
public sealed class HooksResource
{
    private readonly Transport _transport;

    internal HooksResource(Transport transport) => _transport = transport;

    /// <summary>Adds an endpoint. The <see cref="Hook.Secret"/> is in this answer only.</summary>
    public Task<Hook> CreateAsync(CreateHookRequest hook, CancellationToken cancellationToken = default) =>
        _transport.DataAsync<Hook>(HttpMethod.Post, "/hooks", hook, cancellationToken);

    /// <summary>Deletes an endpoint and its pending deliveries.</summary>
    public Task DeleteAsync(string hookId, CancellationToken cancellationToken = default) =>
        _transport.SendAsync<System.Text.Json.JsonElement>(
            HttpMethod.Delete, $"/hooks/{Transport.Segment(hookId)}", null, cancellationToken);
}
