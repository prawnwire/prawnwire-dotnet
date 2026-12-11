using System.Text.Json.Serialization;

namespace Prawnwire;

/// <summary>The organization and API key the client is authenticated as.</summary>
public sealed class Me
{
    /// <summary>The organization.</summary>
    public MeOrganization Org { get; init; } = new();

    /// <summary>The API key in use. The key itself is never returned.</summary>
    public MeKey Key { get; init; } = new();
}

/// <summary>An organization.</summary>
public sealed class MeOrganization
{
    /// <summary>Its id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Its name.</summary>
    public string Name { get; init; } = "";

    /// <summary>Its slug.</summary>
    public string Slug { get; init; } = "";
}

/// <summary>What the API says about the key in use.</summary>
public sealed class MeKey
{
    /// <summary>The key's id.</summary>
    public string Id { get; init; } = "";

    /// <summary>The name it was given.</summary>
    public string Name { get; init; } = "";

    /// <summary>The first characters of the key.</summary>
    public string Prefix { get; init; } = "";

    /// <summary>Such as <c>email:send</c> and <c>agent_mailboxes</c>.</summary>
    public IReadOnlyList<string> Scopes { get; init; } = [];

    /// <summary>Whether it is a test key, which queues nothing.</summary>
    public bool Test { get; init; }

    /// <summary>Addresses and ranges it may be used from. Empty means any.</summary>
    public IReadOnlyList<string> AllowedIps { get; init; } = [];

    /// <summary>Domains it may send from. Empty means any verified domain.</summary>
    public IReadOnlyList<string> AllowedDomains { get; init; } = [];
}

/// <summary>A mail domain of the organization.</summary>
public sealed class SendingDomain
{
    /// <summary>The domain name.</summary>
    public string Domain { get; init; } = "";

    /// <summary><c>pending</c> or <c>verified</c>.</summary>
    public string Status { get; init; } = "";

    /// <summary>ISO 8601, or <see langword="null"/> until verified.</summary>
    public string? VerifiedAt { get; init; }

    /// <summary>ISO 8601.</summary>
    public string CreatedAt { get; init; } = "";
}

/// <summary>A member of the organization.</summary>
public sealed class Member
{
    /// <summary>The member's address.</summary>
    public string Email { get; init; } = "";

    /// <summary>The member's name.</summary>
    public string? Name { get; init; }

    /// <summary><c>admin</c> or <c>member</c>.</summary>
    public string Role { get; init; } = "";

    /// <summary>ISO 8601.</summary>
    public string JoinedAt { get; init; } = "";
}

/// <summary>The plans a customer can choose, and the paid Newsletters tiers.</summary>
public sealed class PlansResult
{
    /// <summary>The selectable plans.</summary>
    [JsonPropertyName("data")]
    public IReadOnlyList<Plan> Plans { get; init; } = [];

    /// <summary>The paid Newsletters tiers.</summary>
    public IReadOnlyList<NewsletterTier> NewsletterTiers { get; init; } = [];

    /// <summary>What applies above the largest tier.</summary>
    public NewsletterLargerVolumes NewsletterLargerVolumes { get; init; } = new();
}

/// <summary>A plan.</summary>
public sealed class Plan
{
    /// <summary>The plan's id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Its name.</summary>
    public string Name { get; init; } = "";

    /// <summary>A short description.</summary>
    public string? Description { get; init; }

    /// <summary>Whether it is the default plan.</summary>
    public bool IsDefault { get; init; }

    /// <summary>True when there is no list price.</summary>
    public bool ContactSales { get; init; }

    /// <summary>Monthly and yearly prices.</summary>
    public PlanPrices Prices { get; init; } = new();

    /// <summary>Months a yearly price saves.</summary>
    public int? AnnualMonthsFree { get; init; }

    /// <summary>What the plan allows.</summary>
    public PlanLimits Limits { get; init; } = new();
}

/// <summary>The prices of a plan or tier.</summary>
public sealed class PlanPrices
{
    /// <summary>Per month.</summary>
    public Money? Month { get; init; }

    /// <summary>Per year.</summary>
    public Money? Year { get; init; }
}

/// <summary>An amount of money.</summary>
public sealed class Money
{
    /// <summary>Decimal text with two places, such as <c>49.00</c>.</summary>
    public string Amount { get; init; } = "";

    /// <summary>The amount in cents.</summary>
    public long AmountMinor { get; init; }

    /// <summary>The currency code.</summary>
    public string Currency { get; init; } = "";
}

/// <summary>The limits of a plan. A limit with no fixed figure is <see langword="null"/>.</summary>
public sealed class PlanLimits
{
    /// <summary>Kept mailboxes.</summary>
    public long? Mailboxes { get; init; }

    /// <summary>Throwaway mailboxes.</summary>
    public long? ThrowawayMailboxes { get; init; }

    /// <summary>Domains.</summary>
    public long? Domains { get; init; }

    /// <summary>Storage in MB.</summary>
    public long? StorageMb { get; init; }

    /// <summary>Aliases.</summary>
    public long? Aliases { get; init; }

    /// <summary>API emails per month.</summary>
    public long? ApiEmailsPerMonth { get; init; }

    /// <summary>Newsletter contacts.</summary>
    public long? NewsletterContacts { get; init; }

    /// <summary>Newsletter sends per month.</summary>
    public long? NewsletterSendsPerMonth { get; init; }
}

/// <summary>A paid Newsletters tier.</summary>
public sealed class NewsletterTier
{
    /// <summary>The tier's id.</summary>
    public string Id { get; init; } = "";

    /// <summary>Its name.</summary>
    public string Name { get; init; } = "";

    /// <summary>Contacts included.</summary>
    public long Contacts { get; init; }

    /// <summary>Sends per month.</summary>
    public long SendsPerMonth { get; init; }

    /// <summary>Monthly and yearly prices.</summary>
    public PlanPrices Prices { get; init; } = new();

    /// <summary>Months a yearly price saves.</summary>
    public int? AnnualMonthsFree { get; init; }
}

/// <summary>What applies above the largest Newsletters tier.</summary>
public sealed class NewsletterLargerVolumes
{
    /// <summary>Whether to contact sales.</summary>
    public bool ContactSales { get; init; }

    /// <summary>The contact count above which that applies.</summary>
    public long AboveContacts { get; init; }
}
