namespace Prawnwire;

/// <summary>The organization's mail domains.</summary>
public sealed class DomainsResource
{
    private readonly Transport _transport;

    internal DomainsResource(Transport transport) => _transport = transport;

    /// <summary>Lists the domains. Needs the <c>domains:read</c> scope.</summary>
    public async Task<IReadOnlyList<SendingDomain>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<SendingDomain[]>(HttpMethod.Get, "/domains", null, cancellationToken).ConfigureAwait(false);
}

/// <summary>The organization's members.</summary>
public sealed class MembersResource
{
    private readonly Transport _transport;

    internal MembersResource(Transport transport) => _transport = transport;

    /// <summary>Lists the members. Needs the <c>members:read</c> scope.</summary>
    public async Task<IReadOnlyList<Member>> ListAsync(CancellationToken cancellationToken = default) =>
        await _transport.DataAsync<Member[]>(HttpMethod.Get, "/members", null, cancellationToken).ConfigureAwait(false);
}

/// <summary>The plans a customer can choose.</summary>
public sealed class PlansResource
{
    private readonly Transport _transport;

    internal PlansResource(Transport transport) => _transport = transport;

    /// <summary>Lists the plans and Newsletters tiers. The route is public.</summary>
    public Task<PlansResult> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GetAsync<PlansResult>("/plans", cancellationToken);
}
