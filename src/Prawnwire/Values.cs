using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Prawnwire;

/// <summary>
/// A value that can be left out, which is different from setting it to <see langword="null"/>. Assign the value itself:
/// <c>Name = "Grace"</c> sends it, <c>Name = null</c> sends <c>null</c>, and not assigning it sends nothing.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
[JsonConverter(typeof(OptionalConverterFactory))]
public readonly record struct Optional<T>
{
    /// <summary>A value that is present, even when it is <see langword="null"/>.</summary>
    /// <param name="value">The value.</param>
    public Optional(T value)
    {
        Value = value;
        IsSet = true;
    }

    /// <summary>Whether a value was set, or was present in the answer.</summary>
    public bool IsSet { get; }

    /// <summary>The value; the default of <typeparamref name="T"/> when <see cref="IsSet"/> is false.</summary>
    public T Value { get; } = default!;

    /// <summary>Wraps a value.</summary>
    /// <param name="value">The value.</param>
    public static implicit operator Optional<T>(T value) => new(value);
}

/// <summary>
/// One address or several, for <c>to</c>, <c>cc</c>, <c>bcc</c> and <c>replyTo</c>. Assign a string, an array, a list
/// or a collection expression. Several are sent comma separated, so quote a display name that contains a comma.
/// </summary>
[JsonConverter(typeof(RecipientsConverter))]
public sealed class Recipients : IEnumerable<string>
{
    private readonly List<string> _addresses = [];

    /// <summary>Creates an empty list.</summary>
    public Recipients()
    {
    }

    private Recipients(IEnumerable<string> addresses) => _addresses.AddRange(addresses);

    /// <summary>Adds an address.</summary>
    /// <param name="address">An address, optionally with a display name.</param>
    public void Add(string address) => _addresses.Add(address);

    /// <summary>One string, sent unchanged. It may itself hold comma separated addresses.</summary>
    /// <param name="address">The address.</param>
    [return: NotNullIfNotNull(nameof(address))]
    public static implicit operator Recipients?(string? address) => address is null ? null : new Recipients([address]);

    /// <summary>Several addresses.</summary>
    /// <param name="addresses">The addresses.</param>
    [return: NotNullIfNotNull(nameof(addresses))]
    public static implicit operator Recipients?(string[]? addresses) => addresses is null ? null : new Recipients(addresses);

    /// <summary>Several addresses.</summary>
    /// <param name="addresses">The addresses.</param>
    [return: NotNullIfNotNull(nameof(addresses))]
    public static implicit operator Recipients?(List<string>? addresses) => addresses is null ? null : new Recipients(addresses);

    /// <inheritdoc />
    public IEnumerator<string> GetEnumerator() => _addresses.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// A date or time for a filter. Assign a <see cref="DateTimeOffset"/> or <see cref="DateTime"/> (sent as ISO 8601 UTC;
/// a <see cref="DateTime"/> of unspecified kind is taken as UTC), or a string such as <c>"2026-10-01"</c>, sent
/// unchanged.
/// </summary>
public readonly record struct PrawnwireDate
{
    private readonly string? _value;

    private PrawnwireDate(string? value) => _value = value;

    /// <summary>A string, sent unchanged.</summary>
    /// <param name="value">A day or a timestamp.</param>
    public static implicit operator PrawnwireDate(string? value) => new(value);

    /// <summary>A moment, sent in UTC.</summary>
    /// <param name="value">The moment.</param>
    public static implicit operator PrawnwireDate(DateTimeOffset value) =>
        new(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));

    /// <summary>A moment, sent in UTC.</summary>
    /// <param name="value">The moment.</param>
    public static implicit operator PrawnwireDate(DateTime value) =>
        (DateTimeOffset)(value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value);

    /// <summary>The text that is sent.</summary>
    public override string ToString() => _value ?? "";
}

internal sealed class RecipientsConverter : JsonConverter<Recipients>
{
    public override Recipients Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetString()!;

    public override void Write(Utf8JsonWriter writer, Recipients value, JsonSerializerOptions options) =>
        writer.WriteStringValue(string.Join(", ", value));
}

internal sealed class OptionalConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Optional<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(OptionalConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()))!;

    private sealed class OptionalConverter<T> : JsonConverter<Optional<T>>
    {
        // A null in the answer is a value that is present.
        public override bool HandleNull => true;

        public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new(JsonSerializer.Deserialize<T>(ref reader, options)!);

        public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Value, options);
    }
}
