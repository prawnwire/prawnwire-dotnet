using System.Text.Json.Nodes;

namespace Prawnwire;

/// <summary>Your own templates, for sending with <see cref="EmailsResource.SendWithTemplateAsync"/>. Needs the <c>templates</c> scope.</summary>
public sealed class TemplatesResource
{
    private readonly Transport _transport;

    internal TemplatesResource(Transport transport) => _transport = transport;

    /// <summary>List templates.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/templates" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Create a template.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/templates", body, null, cancellationToken);

    /// <summary>Validate template content.</summary>
    public Task<JsonNode> ValidateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/templates/validate", body, null, cancellationToken);

    /// <summary>Counts for a template.</summary>
    public Task<JsonNode> StatsAsync(string templateIdOrAlias, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/templates/{Transport.Segment(templateIdOrAlias)}/stats", null, null, cancellationToken);

    /// <summary>Get a template.</summary>
    public Task<JsonNode> GetAsync(string templateIdOrAlias, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/templates/{Transport.Segment(templateIdOrAlias)}", null, null, cancellationToken);

    /// <summary>Edit a template.</summary>
    public Task<JsonNode> EditAsync(string templateIdOrAlias, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Put, $"/templates/{Transport.Segment(templateIdOrAlias)}", body, null, cancellationToken);

    /// <summary>Delete a template.</summary>
    public Task<JsonNode> DeleteAsync(string templateIdOrAlias, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/templates/{Transport.Segment(templateIdOrAlias)}", null, null, cancellationToken);
}

/// <summary>Events about your contacts. They start flows and show in a contact's history.</summary>
public sealed class EventsResource
{
    private readonly Transport _transport;

    internal EventsResource(Transport transport) => _transport = transport;

    /// <summary>Send an event about a contact. An <c>idempotency_key</c> member is sent as the <c>Idempotency-Key</c> header.</summary>
    public Task<JsonNode> SendAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/events", body, "Idempotency-Key", cancellationToken);

    /// <summary>Record up to 1,000 events.</summary>
    public Task<JsonNode> BatchAsync(IEnumerable<JsonObject> events, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/events/batch", new JsonObject { ["events"] = new JsonArray(events.Select(item => (JsonNode?)item.DeepClone()).ToArray()) }, null, cancellationToken);

    /// <summary>List event names.</summary>
    public Task<JsonNode> NamesAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/events/names", null, null, cancellationToken);

    /// <summary>Declare an event name and its property types.</summary>
    public Task<JsonNode> DeclareAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/events/names", body, null, cancellationToken);
}

/// <summary>Saved segments of a list.</summary>
public sealed class SegmentsResource
{
    private readonly Transport _transport;

    internal SegmentsResource(Transport transport) => _transport = transport;

    /// <summary>A list's segments.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/segments" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Save a segment.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/segments", body, null, cancellationToken);

    /// <summary>Count who criteria match, before saving.</summary>
    public Task<JsonNode> CountAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/segments/count", body, null, cancellationToken);

    /// <summary>Change a segment.</summary>
    public Task<JsonNode> UpdateAsync(string segmentId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/segments/{Transport.Segment(segmentId)}", body, null, cancellationToken);

    /// <summary>Delete a segment no campaign, flow or goal uses.</summary>
    public Task<JsonNode> DeleteAsync(string segmentId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/segments/{Transport.Segment(segmentId)}", null, null, cancellationToken);
}

/// <summary>Signup forms.</summary>
public sealed class FormsResource
{
    private readonly Transport _transport;

    internal FormsResource(Transport transport) => _transport = transport;

    /// <summary>Signup forms, each with its address.</summary>
    public Task<JsonNode> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/forms", null, null, cancellationToken);

    /// <summary>Create a signup form.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/forms", body, null, cancellationToken);

    /// <summary>Change a signup form.</summary>
    public Task<JsonNode> UpdateAsync(string formId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/forms/{Transport.Segment(formId)}", body, null, cancellationToken);

    /// <summary>Delete a signup form.</summary>
    public Task<JsonNode> DeleteAsync(string formId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/forms/{Transport.Segment(formId)}", null, null, cancellationToken);
}

/// <summary>Goals a campaign is measured against.</summary>
public sealed class GoalsResource
{
    private readonly Transport _transport;

    internal GoalsResource(Transport transport) => _transport = transport;

    /// <summary>Goals.</summary>
    public Task<JsonNode> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/goals", null, null, cancellationToken);

    /// <summary>Create a goal.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/goals", body, null, cancellationToken);

    /// <summary>Change a goal.</summary>
    public Task<JsonNode> UpdateAsync(string goalId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/goals/{Transport.Segment(goalId)}", body, null, cancellationToken);

    /// <summary>Delete a goal.</summary>
    public Task<JsonNode> DeleteAsync(string goalId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/goals/{Transport.Segment(goalId)}", null, null, cancellationToken);
}

/// <summary>Folders for campaigns, flows and components.</summary>
public sealed class FoldersResource
{
    private readonly Transport _transport;

    internal FoldersResource(Transport transport) => _transport = transport;

    /// <summary>Folders of a kind.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/folders" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Create a folder.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/folders", body, null, cancellationToken);

    /// <summary>Rename a folder.</summary>
    public Task<JsonNode> RenameAsync(string folderId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/folders/{Transport.Segment(folderId)}", body, null, cancellationToken);

    /// <summary>Delete a folder; its items stay.</summary>
    public Task<JsonNode> DeleteAsync(string folderId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/folders/{Transport.Segment(folderId)}", null, null, cancellationToken);

    /// <summary>Move an item into a folder, or out.</summary>
    public Task<JsonNode> MoveAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/folders/move", body, null, cancellationToken);
}

/// <summary>Newsletter campaigns.</summary>
public sealed class CampaignsResource
{
    private readonly Transport _transport;

    internal CampaignsResource(Transport transport) => _transport = transport;

    /// <summary>List campaigns, newest first.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/campaigns" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Create a draft.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/campaigns", body, null, cancellationToken);

    /// <summary>A campaign with its body.</summary>
    public Task<JsonNode> GetAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/campaigns/{Transport.Segment(campaignId)}", null, null, cancellationToken);

    /// <summary>Edit a draft, naming the revision it edits.</summary>
    public Task<JsonNode> UpdateAsync(string campaignId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/campaigns/{Transport.Segment(campaignId)}", body, null, cancellationToken);

    /// <summary>Copy a campaign into a new draft.</summary>
    public Task<JsonNode> DuplicateAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/duplicate", null, null, cancellationToken);

    /// <summary>Send a draft to its checks.</summary>
    public Task<JsonNode> SubmitAsync(string campaignId, JsonObject? body = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/submit", body, null, cancellationToken);

    /// <summary>Send a draft to its checks, to start at a set time.</summary>
    public Task<JsonNode> ScheduleAsync(string campaignId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/schedule", body, null, cancellationToken);

    /// <summary>Pause a scheduled or sending campaign.</summary>
    public Task<JsonNode> PauseAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/pause", null, null, cancellationToken);

    /// <summary>Continue a campaign you paused.</summary>
    public Task<JsonNode> ResumeAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/resume", null, null, cancellationToken);

    /// <summary>Stop a campaign for good.</summary>
    public Task<JsonNode> CancelAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/cancel", null, null, cancellationToken);

    /// <summary>Where a campaign stands and how it did.</summary>
    public Task<JsonNode> ReportAsync(string campaignId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/campaigns/{Transport.Segment(campaignId)}/report", null, null, cancellationToken);

    /// <summary>Attach a goal to a campaign before it sends, or detach it.</summary>
    public Task<JsonNode> AttachGoalAsync(string campaignId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/campaigns/{Transport.Segment(campaignId)}/goal", body, null, cancellationToken);
}

/// <summary>Automated flows.</summary>
public sealed class FlowsResource
{
    private readonly Transport _transport;

    internal FlowsResource(Transport transport) => _transport = transport;

    /// <summary>List flows.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/flows" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Create a flow, off.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/flows", body, null, cancellationToken);

    /// <summary>A flow with its steps and each email's sends.</summary>
    public Task<JsonNode> GetAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/flows/{Transport.Segment(flowId)}", null, null, cancellationToken);

    /// <summary>Edit a flow, naming the revision it edits.</summary>
    public Task<JsonNode> UpdateAsync(string flowId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/flows/{Transport.Segment(flowId)}", body, null, cancellationToken);

    /// <summary>Copy a flow, off.</summary>
    public Task<JsonNode> DuplicateAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/duplicate", null, null, cancellationToken);

    /// <summary>Turn a flow on.</summary>
    public Task<JsonNode> TurnOnAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/turn-on", null, null, cancellationToken);

    /// <summary>Turn a flow off.</summary>
    public Task<JsonNode> TurnOffAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/turn-off", null, null, cancellationToken);

    /// <summary>Pause a flow, keeping every run where it is.</summary>
    public Task<JsonNode> PauseAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/pause", null, null, cancellationToken);

    /// <summary>Resume a paused flow.</summary>
    public Task<JsonNode> ResumeAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/resume", null, null, cancellationToken);

    /// <summary>End every run of a flow.</summary>
    public Task<JsonNode> StopAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/stop", null, null, cancellationToken);

    /// <summary>Add contacts who already match.</summary>
    public Task<JsonNode> BackfillAsync(string flowId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/flows/{Transport.Segment(flowId)}/backfill", body, null, cancellationToken);

    /// <summary>Runs, each step's results and each split test's lanes.</summary>
    public Task<JsonNode> ReportAsync(string flowId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/flows/{Transport.Segment(flowId)}/report", null, null, cancellationToken);
}

/// <summary>Render, check and test an email before it goes out.</summary>
public sealed class NewslettersResource
{
    private readonly Transport _transport;

    internal NewslettersResource(Transport transport) => _transport = transport;

    /// <summary>Render an email as one reader gets it.</summary>
    public Task<JsonNode> RenderAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/newsletters/render", body, null, cancellationToken);

    /// <summary>Run the pre-send checks.</summary>
    public Task<JsonNode> CheckAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/newsletters/check", body, null, cancellationToken);

    /// <summary>Send a test copy of a campaign to the team.</summary>
    public Task<JsonNode> TestAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/newsletters/test", body, null, cancellationToken);
}

/// <summary>Email themes.</summary>
public sealed class ThemesResource
{
    private readonly Transport _transport;

    internal ThemesResource(Transport transport) => _transport = transport;

    /// <summary>List themes.</summary>
    public Task<JsonNode> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/themes", null, null, cancellationToken);

    /// <summary>Create a theme.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/themes", body, null, cancellationToken);

    /// <summary>Change a theme and restyle the emails built with it.</summary>
    public Task<JsonNode> UpdateAsync(string themeId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/themes/{Transport.Segment(themeId)}", body, null, cancellationToken);

    /// <summary>Delete a theme.</summary>
    public Task<JsonNode> DeleteAsync(string themeId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/themes/{Transport.Segment(themeId)}", null, null, cancellationToken);

    /// <summary>Make a theme the one new emails start with.</summary>
    public Task<JsonNode> SetDefaultAsync(string themeId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/themes/{Transport.Segment(themeId)}/default", null, null, cancellationToken);
}

/// <summary>Reusable blocks for emails.</summary>
public sealed class ComponentsResource
{
    private readonly Transport _transport;

    internal ComponentsResource(Transport transport) => _transport = transport;

    /// <summary>List components.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/components" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Create a component.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/components", body, null, cancellationToken);

    /// <summary>A component and where it is used.</summary>
    public Task<JsonNode> GetAsync(string componentId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/components/{Transport.Segment(componentId)}", null, null, cancellationToken);

    /// <summary>Change a component and its unedited copies.</summary>
    public Task<JsonNode> UpdateAsync(string componentId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/components/{Transport.Segment(componentId)}", body, null, cancellationToken);

    /// <summary>Delete a component.</summary>
    public Task<JsonNode> DeleteAsync(string componentId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/components/{Transport.Segment(componentId)}", null, null, cancellationToken);
}

/// <summary>Email footers.</summary>
public sealed class FootersResource
{
    private readonly Transport _transport;

    internal FootersResource(Transport transport) => _transport = transport;

    /// <summary>List footers.</summary>
    public Task<JsonNode> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/footers", null, null, cancellationToken);

    /// <summary>Create a footer.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/footers", body, null, cancellationToken);

    /// <summary>Change a footer and the emails that use it.</summary>
    public Task<JsonNode> UpdateAsync(string footerId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/footers/{Transport.Segment(footerId)}", body, null, cancellationToken);

    /// <summary>Delete a footer.</summary>
    public Task<JsonNode> DeleteAsync(string footerId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/footers/{Transport.Segment(footerId)}", null, null, cancellationToken);

    /// <summary>Make a footer the organization's default.</summary>
    public Task<JsonNode> SetDefaultAsync(string footerId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, $"/footers/{Transport.Segment(footerId)}/default", null, null, cancellationToken);
}

/// <summary>Images for emails.</summary>
public sealed class AssetsResource
{
    private readonly Transport _transport;

    internal AssetsResource(Transport transport) => _transport = transport;

    /// <summary>Page the image library, newest first.</summary>
    public Task<JsonNode> ListAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/assets" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Upload an image, prepared for email.</summary>
    public Task<JsonNode> UploadAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/assets", body, null, cancellationToken);

    /// <summary>Change an image's name or alt text.</summary>
    public Task<JsonNode> UpdateAsync(string assetId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/assets/{Transport.Segment(assetId)}", body, null, cancellationToken);

    /// <summary>Remove an image from the library.</summary>
    public Task<JsonNode> DeleteAsync(string assetId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/assets/{Transport.Segment(assetId)}", null, null, cancellationToken);
}

/// <summary>The addresses a list can send from.</summary>
public sealed class SendingAddressesResource
{
    private readonly Transport _transport;

    internal SendingAddressesResource(Transport transport) => _transport = transport;

    /// <summary>The addresses Prawnwire sends from.</summary>
    public Task<JsonNode> ListAsync(CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/sending-addresses", null, null, cancellationToken);
}

public sealed partial class ContactsResource
{
    /// <summary>Create or update up to 1,000 contacts.</summary>
    public Task<JsonNode> BatchAsync(IEnumerable<JsonObject> contacts, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/contacts/batch", new JsonObject { ["contacts"] = new JsonArray(contacts.Select(item => (JsonNode?)item.DeepClone()).ToArray()) }, null, cancellationToken);

    /// <summary>Delete a contact.</summary>
    public Task<JsonNode> DeleteAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/contacts/delete", body, null, cancellationToken);

    /// <summary>Whether a contact is kept from newsletter mail, and why.</summary>
    public Task<JsonNode> SuppressionAsync(JsonObject? query = null, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, "/contacts/suppression" + Transport.Query(query), null, null, cancellationToken);

    /// <summary>Subscribe a bounced contact again.</summary>
    public Task<JsonNode> SuppressionRemoveAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/contacts/suppression/remove", body, null, cancellationToken);
}

public sealed partial class ListsResource
{
    /// <summary>Create a list.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/lists", body, null, cancellationToken);

    /// <summary>A list with its settings.</summary>
    public Task<JsonNode> GetAsync(string listId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/lists/{Transport.Segment(listId)}", null, null, cancellationToken);

    /// <summary>Change a list.</summary>
    public Task<JsonNode> UpdateAsync(string listId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Patch, $"/lists/{Transport.Segment(listId)}", body, null, cancellationToken);

    /// <summary>Delete a list; its contacts stay.</summary>
    public Task<JsonNode> DeleteAsync(string listId, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/lists/{Transport.Segment(listId)}", null, null, cancellationToken);

    /// <summary>Give a list its own footer, or null for the default.</summary>
    public Task<JsonNode> SetFooterAsync(string listId, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Put, $"/lists/{Transport.Segment(listId)}/footer", body, null, cancellationToken);
}

public sealed partial class FieldsResource
{
    /// <summary>Create a contact field.</summary>
    public Task<JsonNode> CreateAsync(JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Post, "/fields", body, null, cancellationToken);

    /// <summary>Delete a contact field.</summary>
    public Task<JsonNode> DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Delete, $"/fields/{Transport.Segment(key)}", null, null, cancellationToken);
}

public sealed partial class SuppressionsResource
{
    /// <summary>How long hard bounces stay suppressed.</summary>
    public Task<JsonNode> SettingsAsync(string stream, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Get, $"/message-streams/{Transport.Segment(stream)}/suppressions/settings", null, null, cancellationToken);

    /// <summary>Lift hard bounces after a number of days, or keep them.</summary>
    public Task<JsonNode> UpdateSettingsAsync(string stream, JsonObject body, CancellationToken cancellationToken = default) =>
        _transport.GenericAsync(HttpMethod.Put, $"/message-streams/{Transport.Segment(stream)}/suppressions/settings", body, null, cancellationToken);
}
