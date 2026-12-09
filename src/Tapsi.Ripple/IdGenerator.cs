using System;

namespace Tapsi.Ripple;

/// <summary>Generates unique identifiers.</summary>
internal static class IdGenerator
{
    /// <summary>Generates a UUID v4 string.</summary>
    internal static string Generate() => Guid.NewGuid().ToString();
}
