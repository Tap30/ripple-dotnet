using System.Reflection;

namespace Tapsi.Ripple;

/// <summary>Reports the SDK name and the version stamped into the assembly at build time.</summary>
internal static class SdkVersion
{
    /// <summary>The SDK name reported in every event.</summary>
    internal const string Name = "ripple-dotnet";

    /// <summary>The version reported when no version was stamped into the assembly.</summary>
    internal const string DevelopmentVersion = "0.0.0-dev";

    /// <summary>Gets the SDK information reported in every event.</summary>
    internal static SdkInfo Info { get; } = new() { Name = Name, Version = Resolve(typeof(SdkVersion).Assembly) };

    /// <summary>Reads the informational version of an assembly, without any <c>+metadata</c> suffix.</summary>
    internal static string Resolve(Assembly assembly)
    {
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(version))
        {
            return DevelopmentVersion;
        }

        var plus = version.IndexOf('+', System.StringComparison.Ordinal);

        return plus < 0 ? version : version[..plus];
    }
}
