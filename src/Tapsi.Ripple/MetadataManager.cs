using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Text.Json;
using Tapsi.Ripple.Json;

namespace Tapsi.Ripple;

/// <summary>
/// Stores global metadata. Values are converted to JSON when set, so an event's metadata snapshot is
/// immutable and an unserializable value fails fast. Snapshots are cached until the next mutation.
/// </summary>
internal sealed class MetadataManager
{
    private readonly object _gate = new();
    private readonly Dictionary<string, object?> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, JsonElement> _json = new(StringComparer.Ordinal);
    private IReadOnlyDictionary<string, object?>? _snapshot;
    private IReadOnlyDictionary<string, JsonElement>? _jsonSnapshot;

    /// <summary>Gets a value indicating whether no metadata is set.</summary>
    internal bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return _values.Count == 0;
            }
        }
    }

    /// <summary>Sets a metadata value, replacing any previous value for the key.</summary>
    internal void Set(string key, object? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        JsonElement element;

        try
        {
            element = value is null ? JsonSerializer.SerializeToElement<object?>(null) : RippleJson.ToElement(value);
        }
        catch (Exception ex) when (ex is NotSupportedException or JsonException)
        {
            throw new ArgumentException($"Metadata value for `{key}` cannot be serialized to JSON.", nameof(value), ex);
        }

        lock (_gate)
        {
            _values[key] = value;
            _json[key] = element;
            _snapshot = null;
            _jsonSnapshot = null;
        }
    }

    /// <summary>Gets a shallow, read-only snapshot of every value, or <see langword="null"/> when none is set.</summary>
    internal IReadOnlyDictionary<string, object?>? GetAll()
    {
        lock (_gate)
        {
            if (_values.Count == 0)
            {
                return null;
            }

            return _snapshot ??= _values.ToFrozenDictionary(StringComparer.Ordinal);
        }
    }

    /// <summary>Gets the JSON form of the metadata, or <see langword="null"/> when none is set.</summary>
    internal IReadOnlyDictionary<string, JsonElement>? GetJsonSnapshot()
    {
        lock (_gate)
        {
            if (_json.Count == 0)
            {
                return null;
            }

            return _jsonSnapshot ??= _json.ToFrozenDictionary(StringComparer.Ordinal);
        }
    }

    /// <summary>Removes every value.</summary>
    internal void Clear()
    {
        lock (_gate)
        {
            _values.Clear();
            _json.Clear();
            _snapshot = null;
            _jsonSnapshot = null;
        }
    }
}
