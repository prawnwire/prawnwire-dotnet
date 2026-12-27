using System.Text.Json.Nodes;

namespace Prawnwire.Tests;

/// <summary>The naming rules of the Templates and Newsletters operations (conformance README, 2.1), for the harness.</summary>
internal static class WireNames
{
    // Values under these keys keep their own names, nested keys included.
    private static readonly HashSet<string> Verbatim =
    [
        "fields", "metadata", "properties", "templateModel", "testRenderModel", "suggestedTemplateModel", "blocks", "trigger",
        "config", "scope", "criteria", "rule", "style", "listBlocks", "allBlocks", "goal", "lanes", "steps", "lists", "event", "email",
    ];

    private static string Wire(string key, string style)
    {
        if (style == "email")
        {
            var pascal = char.ToUpperInvariant(key[0]) + key[1..];
            return pascal.EndsWith("Id", StringComparison.Ordinal) && pascal is not ("TemplateId" or "AssociatedServerId")
                ? pascal[..^2] + "ID"
                : pascal;
        }

        return string.Concat(key.Select(c => char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : c.ToString()));
    }

    private static string Camel(string key)
    {
        if (char.IsUpper(key[0]))
        {
            var lower = char.ToLowerInvariant(key[0]) + key[1..];
            return lower.EndsWith("ID", StringComparison.Ordinal) ? lower[..^2] + "Id" : lower;
        }

        var parts = key.Split('_');
        return parts[0] + string.Concat(parts.Skip(1).Select(p => p.Length == 0 ? p : char.ToUpperInvariant(p[0]) + p[1..]));
    }

    private static JsonNode? Rename(JsonNode? node, Func<string, string> name, bool wireSide)
    {
        switch (node)
        {
            case JsonObject map:
                var renamed = new JsonObject();
                foreach (var (key, value) in map)
                {
                    var camel = wireSide ? Camel(key) : key;
                    renamed[name(key)] = Verbatim.Contains(camel) ? value?.DeepClone() : Rename(value, name, wireSide);
                }

                return renamed;
            case JsonArray list:
                return new JsonArray(list.Select(item => Rename(item, name, wireSide)).ToArray());
            default:
                return node?.DeepClone();
        }
    }

    /// <summary>A neutral camelCase input as the route writes it.</summary>
    public static JsonNode? ToWire(JsonNode? node, string style) => Rename(node, key => Wire(key, style), false);

    /// <summary>A wire answer in the neutral camelCase form.</summary>
    public static JsonNode? ToNeutral(JsonNode? node) => Rename(node, Camel, true);
}
