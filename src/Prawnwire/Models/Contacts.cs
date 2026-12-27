using System.Text.Json.Serialization;

namespace Prawnwire;

/// <summary>A newsletter contact to create or update, found by <see cref="Email"/>.</summary>
public sealed class UpsertContactRequest
{
    /// <summary>The contact's address. A new contact needs one; an existing one can be found by <see cref="UserId"/> alone.</summary>
    public string? Email { get; init; }

    /// <summary>Your own id for the contact, unique in the organization. Set <see cref="Email"/>, this or both.</summary>
    public string? UserId { get; init; }

    /// <summary>A language tag such as <c>en</c> or <c>pt-BR</c>. Leave unset to keep it; set <see langword="null"/> to clear it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Optional<string?> Language { get; init; }

    /// <summary><see langword="false"/> keeps a new contact out of the audience, or unsubscribes an existing one.</summary>
    public bool? Subscribed { get; init; }

    /// <summary>Leave unset to keep the name; set <see langword="null"/> to clear it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Optional<string?> Name { get; init; }

    /// <summary>Field values by key: a string, a number, or <see langword="null"/> to clear the field.</summary>
    public IReadOnlyDictionary<string, object?>? Fields { get; init; }

    /// <summary>Tags to add.</summary>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>List ids.</summary>
    public IReadOnlyList<string>? Lists { get; init; }

    /// <summary>How the person agreed. Required for a new contact.</summary>
    public string? ConsentStatement { get; init; }
}

/// <summary>The contact, and whether it is new.</summary>
public sealed class UpsertContactResult
{
    /// <summary>True when a new contact was created.</summary>
    public bool Created { get; init; }

    /// <summary>The contact.</summary>
    [JsonPropertyName("data")]
    public Contact Contact { get; init; } = new();
}

/// <summary>A newsletter contact.</summary>
public sealed class Contact
{
    /// <summary>The contact id.</summary>
    public string Id { get; init; } = "";

    /// <summary>The address.</summary>
    public string Email { get; init; } = "";

    /// <summary>Your own id for the contact, or <see langword="null"/>.</summary>
    public string? UserId { get; init; }

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The language tag, such as <c>en</c>; <see langword="null"/> when the API sends none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; init; }

    /// <summary><c>subscribed</c>, <c>unsubscribed</c>, <c>bounced</c> or <c>complained</c>.</summary>
    public string Status { get; init; } = "";

    /// <summary>Tags.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>Field values by field key.</summary>
    public IReadOnlyDictionary<string, string> Fields { get; init; } = new Dictionary<string, string>();

    /// <summary>List ids; <see langword="null"/> on paged listings and recent contacts, which leave them out.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Lists { get; init; }

    /// <summary>Where the consent came from.</summary>
    public ContactConsent Consent { get; init; } = new();

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string StatusChangedAt { get; init; } = "";
}

/// <summary>A contact's consent.</summary>
public sealed class ContactConsent
{
    /// <summary>Such as <c>api</c>, <c>form</c> or <c>import</c>.</summary>
    public string Source { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string At { get; init; } = "";
}

/// <summary>Filters for <see cref="ContactsResource.ListAsync"/>.</summary>
public sealed class ListContactsRequest
{
    /// <summary>An exact lookup. When set, the API ignores everything else and gives no total.</summary>
    public string? Email { get; init; }

    /// <summary>An exact lookup by your own id, like <see cref="Email"/>.</summary>
    public string? UserId { get; init; }

    /// <summary>Page size, 1 to 200. The API defaults to 50.</summary>
    public int? Limit { get; init; }

    /// <summary>Contacts to skip.</summary>
    public int? Offset { get; init; }

    /// <summary>A contact status.</summary>
    public string? Status { get; init; }

    /// <summary>Only contacts with this tag.</summary>
    public string? Tag { get; init; }
}

/// <summary>A page of contacts, or the result of a lookup by email.</summary>
public sealed class ContactPage
{
    /// <summary>The contacts.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<Contact> Contacts { get; init; } = [];

    /// <summary>How many match; <see langword="null"/> for a lookup by email.</summary>
    public int? Total { get; init; }
}

/// <summary>A contact list.</summary>
public sealed class ContactList
{
    /// <summary>The list id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Its name.</summary>
    public string Name { get; init; } = "";

    /// <summary>Whether joining needs confirmation.</summary>
    public bool DoubleOptIn { get; init; }

    /// <summary>Subscribed members.</summary>
    public int MemberCount { get; init; }

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";
}

/// <summary>A contact field.</summary>
public sealed class ContactField
{
    /// <summary>The key used in <c>fields</c>.</summary>
    public string Key { get; init; } = "";

    /// <summary>The label shown.</summary>
    public string Label { get; init; } = "";

    /// <summary><c>text</c>, <c>number</c> or <c>date</c>.</summary>
    public string Type { get; init; } = "";
}

/// <summary>A tag in use.</summary>
public sealed class TagCount
{
    /// <summary>The tag.</summary>
    public string Tag { get; init; } = "";

    /// <summary>Contacts that have it.</summary>
    public int Count { get; init; }
}

/// <summary>A webhook endpoint to add for one Newsletters event.</summary>
public sealed class CreateHookRequest
{
    /// <summary>Such as <c>subscribed</c>, <c>unsubscribed</c>, <c>bounced</c> or <c>clicked</c>.</summary>
    public required string Event { get; init; }

    /// <summary>A public https address.</summary>
    public required string TargetUrl { get; init; }
}

/// <summary>A new Newsletters webhook endpoint.</summary>
public sealed class Hook
{
    /// <summary>The endpoint id.</summary>
    public string Id { get; init; } = "";

    /// <summary>The event it hears.</summary>
    public string Event { get; init; } = "";

    /// <summary>Where deliveries go.</summary>
    public string TargetUrl { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";

    /// <summary>The <c>whsec_</c> signing secret. It is shown once.</summary>
    public string Secret { get; init; } = "";
}
