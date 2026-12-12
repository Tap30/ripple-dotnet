using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tapsi.Ripple.Json;

/// <summary>Request body of a batch send: <c>{ "events": [...] }</c>.</summary>
internal sealed class EventsRequest
{
    [JsonPropertyName("events")]
    public required IReadOnlyList<Event> Events { get; init; }
}

/// <summary>Serializes an enum as its camelCase member name (for example <c>AppState.Opened</c> as <c>opened</c>).</summary>
internal sealed class CamelCaseEnumConverter : JsonStringEnumConverter
{
    public CamelCaseEnumConverter()
        : base(JsonNamingPolicy.CamelCase)
    {
    }
}

/// <summary>Source-generated serialization for the SDK-owned wire types.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(Event))]
[JsonSerializable(typeof(EventsRequest))]
internal sealed partial class RippleJsonContext : JsonSerializerContext
{
}

/// <summary>Serialization helpers shared by the client, dispatcher, and adapters.</summary>
internal static class RippleJson
{
    /// <summary>Options for user and predefined payloads: camelCase names and nulls omitted. Enums name their own wire format.</summary>
    internal static JsonSerializerOptions PayloadOptions { get; } = CreatePayloadOptions();

    /// <summary>Serializes a value to a JSON element using <see cref="PayloadOptions"/>.</summary>
    internal static JsonElement ToElement(object value) =>
        JsonSerializer.SerializeToElement(value, value.GetType(), PayloadOptions);

    /// <summary>Serializes the <c>{ "events": [...] }</c> request body.</summary>
    internal static byte[] SerializeRequest(IReadOnlyList<Event> events) =>
        JsonSerializer.SerializeToUtf8Bytes(new EventsRequest { Events = events }, RippleJsonContext.Default.EventsRequest);

    /// <summary>Gets the size in UTF-8 bytes of an event's JSON form.</summary>
    internal static int SerializedSize(Event value) =>
        JsonSerializer.SerializeToUtf8Bytes(value, RippleJsonContext.Default.Event).Length;

    private static JsonSerializerOptions CreatePayloadOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }
}
