using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tapsi.Ripple;

/// <summary>Information about the SDK that produced an event.</summary>
public sealed record SdkInfo
{
    /// <summary>Gets the SDK name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Gets the SDK version.</summary>
    [JsonPropertyName("version")]
    public required string Version { get; init; }
}

/// <summary>Describes the runtime environment that produced an event. This SDK always reports the server platform.</summary>
public sealed record Platform
{
    /// <summary>Gets the platform type discriminator (<c>server</c> for this SDK).</summary>
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    /// <summary>Gets the server platform descriptor.</summary>
    public static Platform Server { get; } = new() { Type = "server" };
}

/// <summary>An enriched, immutable event as sent to the Ripple endpoint and persisted by storage adapters.</summary>
public sealed record Event
{
    /// <summary>Gets the event identifier name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Gets the event data as a JSON object, or <see langword="null"/>.</summary>
    [JsonPropertyName("payload")]
    public JsonElement? Payload { get; init; }

    /// <summary>Gets the Unix timestamp, in milliseconds, at which the event was created.</summary>
    [JsonPropertyName("issuedAt")]
    public required long IssuedAt { get; init; }

    /// <summary>Gets the unique event identifier (UUID v4).</summary>
    [JsonPropertyName("eventId")]
    public required string EventId { get; init; }

    /// <summary>Gets the anonymous identifier of the client that created the event.</summary>
    [JsonPropertyName("anonymousId")]
    public required string AnonymousId { get; init; }

    /// <summary>Gets the authenticated user identifier, or <see langword="null"/> when no user is identified.</summary>
    [JsonPropertyName("userId")]
    public string? UserId { get; init; }

    /// <summary>Gets the schema version of the event payload, or <see langword="null"/>.</summary>
    [JsonPropertyName("schemaVersion")]
    public string? SchemaVersion { get; init; }

    /// <summary>Gets the global metadata snapshot taken when the event was created, or <see langword="null"/> when none is set.</summary>
    [JsonPropertyName("metadata")]
    public IReadOnlyDictionary<string, JsonElement>? Metadata { get; init; }

    /// <summary>Gets information about the SDK that created the event.</summary>
    [JsonPropertyName("sdk")]
    public required SdkInfo Sdk { get; init; }

    /// <summary>Gets the platform that created the event.</summary>
    [JsonPropertyName("platform")]
    public Platform? Platform { get; init; }
}
