using System.Text.Json;

namespace Tapsi.Ripple.Tests.Fakes;

internal static class TestEvents
{
    internal static Event Create(
        string name = "test_event",
        long issuedAt = 1_700_000_000_000,
        string eventId = "event-id",
        string? userId = null,
        object? payload = null) =>
        new()
        {
            Name = name,
            Payload = payload is null ? null : JsonSerializer.SerializeToElement(payload),
            IssuedAt = issuedAt,
            EventId = eventId,
            AnonymousId = "anon-user-123",
            UserId = userId,
            SchemaVersion = null,
            Metadata = null,
            Sdk = new SdkInfo { Name = "sdk", Version = "x.y.z" },
            Platform = null,
        };

    /// <summary>Creates events named <c>e1</c>, <c>e2</c>, ... with increasing timestamps.</summary>
    internal static Event[] Many(int count, long firstIssuedAt = 1_700_000_000_000)
    {
        var events = new Event[count];

        for (var i = 0; i < count; i++)
        {
            events[i] = Create($"e{i + 1}", firstIssuedAt + i, $"id-{i + 1}");
        }

        return events;
    }
}
