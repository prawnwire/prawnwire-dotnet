namespace Prawnwire;

/// <summary>
/// The Prawnwire API. Create one and share it: it is safe to use from many threads at once and holds no per-request
/// state. It never retries a request, so a send is never repeated behind your back.
/// </summary>
/// <example>
/// <code>
/// var client = new PrawnwireClient(apiKey);
/// var sent = await client.Emails.SendAsync(new SendEmailRequest
/// {
///     From = "ada@example.com",
///     To = "grace@example.org",
///     Subject = "Welcome",
///     Text = "Hi Grace.",
/// });
/// </code>
/// </example>
public sealed class PrawnwireClient
{
    private readonly Transport _transport;

    /// <summary>Creates a client for the production API.</summary>
    /// <param name="apiKey">The API key. When <see langword="null"/>, <c>PRAWNWIRE_API_KEY</c> is read.</param>
    /// <exception cref="PrawnwireException">With code <c>missing_api_key</c> when there is no key.</exception>
    public PrawnwireClient(string? apiKey = null)
        : this(new PrawnwireClientOptions { ApiKey = apiKey })
    {
    }

    /// <summary>Creates a client with options and, if you like, your own <see cref="HttpClient"/>.</summary>
    /// <param name="options">The key, base URL and timeout. Read once, here.</param>
    /// <param name="httpClient">
    /// The client to send with. Its own <see cref="HttpClient.Timeout"/> still applies. When <see langword="null"/>, a
    /// shared one is used.
    /// </param>
    /// <exception cref="PrawnwireException">With code <c>missing_api_key</c> when there is no key.</exception>
    public PrawnwireClient(PrawnwireClientOptions options, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _transport = new Transport(options, httpClient);
        Emails = new EmailsResource(_transport);
        Suppressions = new SuppressionsResource(_transport);
        Domains = new DomainsResource(_transport);
        Members = new MembersResource(_transport);
        Plans = new PlansResource(_transport);
        Contacts = new ContactsResource(_transport);
        Lists = new ListsResource(_transport);
        Fields = new FieldsResource(_transport);
        Tags = new TagsResource(_transport);
        Hooks = new HooksResource(_transport);
        AgentMailboxes = new AgentMailboxesResource(_transport);
        AgentWebhooks = new AgentWebhooksResource(_transport);
    }

    /// <summary>Sending, and reading message activity.</summary>
    public EmailsResource Emails { get; }

    /// <summary>Addresses the organization will not send to.</summary>
    public SuppressionsResource Suppressions { get; }

    /// <summary>The organization's mail domains.</summary>
    public DomainsResource Domains { get; }

    /// <summary>The organization's members.</summary>
    public MembersResource Members { get; }

    /// <summary>The plans a customer can choose.</summary>
    public PlansResource Plans { get; }

    /// <summary>Newsletter contacts.</summary>
    public ContactsResource Contacts { get; }

    /// <summary>Newsletter contact lists.</summary>
    public ListsResource Lists { get; }

    /// <summary>Newsletter contact fields.</summary>
    public FieldsResource Fields { get; }

    /// <summary>Newsletter contact tags.</summary>
    public TagsResource Tags { get; }

    /// <summary>Webhook endpoints for Newsletters events.</summary>
    public HooksResource Hooks { get; }

    /// <summary>Mailboxes for AI agents and test runners.</summary>
    public AgentMailboxesResource AgentMailboxes { get; }

    /// <summary>Webhook endpoints for agent mailbox events.</summary>
    public AgentWebhooksResource AgentWebhooks { get; }

    /// <summary>The organization and API key the client is authenticated as. Needs no scope.</summary>
    public Task<Me> MeAsync(CancellationToken cancellationToken = default) => _transport.GetAsync<Me>("/me", cancellationToken);
}
