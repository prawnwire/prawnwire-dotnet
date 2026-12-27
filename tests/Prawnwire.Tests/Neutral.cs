using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Prawnwire.Tests;

/// <summary>Between the cases' language-neutral JSON and this SDK's types (section 2 of the conformance README).</summary>
internal static class Neutral
{
    // Results are compared by their C# property names in camelCase, so the public names are what is tested.
    private static readonly JsonSerializerOptions Results = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                type =>
                {
                    foreach (var property in type.Properties)
                    {
                        if (property.AttributeProvider is PropertyInfo declared)
                        {
                            property.Name = JsonNamingPolicy.CamelCase.ConvertName(declared.Name);
                        }
                    }
                },
            },
        },
    };

    public static JsonElement Result(object? value) => value is System.Text.Json.Nodes.JsonNode node
        ? JsonSerializer.SerializeToElement(WireNames.ToNeutral(node))
        : value is AttachmentDownload download
        ? JsonSerializer.SerializeToElement(new
        {
            contentBase64 = Convert.ToBase64String(download.Content),
            contentType = download.ContentType,
            filename = download.Filename,
        })
        : JsonSerializer.SerializeToElement(value, Results);

    /// <summary>Builds an SDK request from the case's input. A key the type has no property for is an error.</summary>
    public static T Bind<T>(JsonElement input, params string[] positional) => (T)Value(typeof(T), input, positional)!;

    private static object? Value(Type type, JsonElement value, string[] positional)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(Optional<string?>))
        {
            return new Optional<string?>(value.GetString());
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        var isString = value.ValueKind == JsonValueKind.String;
        if (type == typeof(Recipients))
        {
            return isString ? (Recipients)value.GetString()! : (Recipients)Bind<string[]>(value);
        }

        if (type == typeof(AgentRecipients))
        {
            if (value.ValueKind == JsonValueKind.Array)
            {
                return (AgentRecipients)Bind<AgentRecipient[]>(value);
            }

            return isString ? (AgentRecipients)value.GetString()! : (AgentRecipients)Bind<AgentRecipient>(value);
        }

        if (type == typeof(AgentRecipient) && isString)
        {
            return (AgentRecipient)value.GetString()!;
        }

        if (type == typeof(PrawnwireDate))
        {
            return isString
                ? (PrawnwireDate)value.GetString()
                : (PrawnwireDate)value.GetProperty("$datetime").GetDateTimeOffset();
        }

        if (type == typeof(AttachmentContent))
        {
            return isString
                ? (AttachmentContent)value.GetString()!
                : (AttachmentContent)value.GetProperty("$bytesBase64").GetBytesFromBase64();
        }

        if (type == typeof(EmailHeaders))
        {
            if (value.ValueKind == JsonValueKind.Object)
            {
                return (EmailHeaders)value.Deserialize<Dictionary<string, string>>()!;
            }

            var headers = new EmailHeaders();
            foreach (var header in value.EnumerateArray())
            {
                headers.Add(header.GetProperty("name").GetString()!, header.GetProperty("value").GetString()!);
            }

            return headers;
        }

        if (type == typeof(string))
        {
            return value.GetString();
        }

        if (type == typeof(int))
        {
            return value.GetInt32();
        }

        if (type == typeof(bool))
        {
            return value.GetBoolean();
        }

        if (type == typeof(object))
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetInt64(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => value.Clone(),
            };
        }

        if (type.IsArray || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
        {
            var elementType = type.IsArray ? type.GetElementType()! : type.GetGenericArguments()[0];
            var array = Array.CreateInstance(elementType, value.GetArrayLength());
            for (var index = 0; index < array.Length; index++)
            {
                array.SetValue(Value(elementType, value[index], []), index);
            }

            return array;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>))
        {
            var valueType = type.GetGenericArguments()[1];
            var map = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), valueType))!;
            foreach (var entry in value.EnumerateObject())
            {
                map.Add(entry.Name, Value(valueType, entry.Value, []));
            }

            return map;
        }

        var result = Activator.CreateInstance(type)!;
        foreach (var entry in value.EnumerateObject().Where(entry => !positional.Contains(entry.Name)))
        {
            var property = type.GetProperties()
                .SingleOrDefault(candidate => JsonNamingPolicy.CamelCase.ConvertName(candidate.Name) == entry.Name)
                ?? throw new InvalidOperationException($"{type.Name} has no property for '{entry.Name}'.");
            property.SetValue(result, Value(property.PropertyType, entry.Value, []));
        }

        return result;
    }

    /// <summary>Deep equality: numbers by value, strings never equal numbers, object key order ignored.</summary>
    public static bool Same(JsonElement actual, JsonElement expected) => (actual.ValueKind, expected.ValueKind) switch
    {
        (JsonValueKind.Object, JsonValueKind.Object) =>
            actual.EnumerateObject().Count() == expected.EnumerateObject().Count() &&
            expected.EnumerateObject().All(entry => actual.TryGetProperty(entry.Name, out var found) && Same(found, entry.Value)),
        (JsonValueKind.Array, JsonValueKind.Array) =>
            actual.GetArrayLength() == expected.GetArrayLength() &&
            actual.EnumerateArray().Zip(expected.EnumerateArray()).All(pair => Same(pair.First, pair.Second)),
        (JsonValueKind.Number, JsonValueKind.Number) => actual.GetDecimal() == expected.GetDecimal(),
        (JsonValueKind.String, JsonValueKind.String) => actual.GetString() == expected.GetString(),
        var (left, right) => left == right && left is JsonValueKind.Null or JsonValueKind.True or JsonValueKind.False,
    };
}
