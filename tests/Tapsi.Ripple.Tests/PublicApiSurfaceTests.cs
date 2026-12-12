using System;
using System.Linq;
using System.Reflection;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Telemetry;
using Xunit;

namespace Tapsi.Ripple.Tests;

/// <summary>Checks the public surface against <c>specs/002-add-dotnet-sdk/contracts/dotnet-public-api.md</c>.</summary>
public class PublicApiSurfaceTests
{
    private static readonly Assembly _sdk = typeof(RippleClient).Assembly;

    private static string[] PublicMethodNames(Type type) =>
        [.. type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.Name)
            .Distinct()
            .Order(StringComparer.Ordinal)];

    [Fact]
    public void TheClientExposesEveryOperationOfTheContract()
    {
        var expected = new[]
        {
            "Clicked", "Dispose", "FlushAsync", "GetAnonymousId", "GetMetadata", "GetUserId", "Identify",
            "InitAsync", "Screen", "SetMetadata", "Track", "Viewed",
        };

        Assert.Equal(expected, PublicMethodNames(typeof(RippleClient)));
        Assert.NotNull(typeof(RippleClient).GetProperty(nameof(RippleClient.Events)));
        Assert.True(typeof(IDisposable).IsAssignableFrom(typeof(RippleClient)));
    }

    [Fact]
    public void OnlyInitAndFlushAreAsynchronous()
    {
        var asynchronous = typeof(RippleClient)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => typeof(System.Threading.Tasks.Task).IsAssignableFrom(m.ReturnType))
            .Select(m => m.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["FlushAsync", "InitAsync"], asynchronous);
    }

    [Fact]
    public void TheEventsNamespaceHasOneMethodPerPredefinedEventExceptTheClientMethods()
    {
        var methods = PublicMethodNames(typeof(EventsNamespace));

        Assert.Equal(45, methods.Length);
        Assert.Contains("OrderReviewed", methods);
        Assert.DoesNotContain("Clicked", methods);
    }

    [Fact]
    public void TheAdapterContractsMatch()
    {
        Assert.Equal(["SendAsync"], PublicMethodNames(typeof(IHttpAdapter)));
        Assert.Equal(["ClearAsync", "CloseAsync", "InitAsync", "LoadAsync", "SaveAsync"], PublicMethodNames(typeof(IStorageAdapter)));
        Assert.Equal(["Debug", "Error", "Info", "Warn"], PublicMethodNames(typeof(ILoggerAdapter)));
        Assert.Equal(["Debug", "Info", "Warn", "Error", "None"], Enum.GetNames<LogLevel>());
        Assert.True(typeof(IHttpAdapter).IsAssignableFrom(typeof(HttpClientAdapter)));
        Assert.True(typeof(IStorageAdapter).IsAssignableFrom(typeof(NoOpStorageAdapter)));
        Assert.True(typeof(ILoggerAdapter).IsAssignableFrom(typeof(ConsoleLoggerAdapter)));
        Assert.True(typeof(ILoggerAdapter).IsAssignableFrom(typeof(NoOpLoggerAdapter)));
        Assert.True(typeof(Exception).IsAssignableFrom(typeof(StorageQuotaExceededException)));
    }

    [Fact]
    public void TheConfigurationHasEveryContractOption()
    {
        var names = typeof(RippleConfig).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "ApiKey", "ApiKeyHeader", "BatchOptions", "Endpoint", "EventSampler", "EventTtl", "Hooks", "HttpAdapter",
                "LoggerAdapter", "MaxBufferSize", "RetryOptions", "StorageAdapter", "TelemetryOptions",
            ],
            names);
        Assert.Equal(["Interval", "MaxPayloadSize", "Size"], typeof(BatchOptions).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["BackoffFactor", "MaxAttempts", "MaxDelay", "MinDelay"], typeof(RetryOptions).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["Disabled", "Endpoint", "FlushInterval"], typeof(TelemetryOptions).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["OnDrop", "OnEnqueue", "OnFlush", "OnRetry", "OnSendFailure", "OnSendSuccess"],
            typeof(TelemetryHooks).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryPublicTypeLivesUnderTheSdkNamespace()
    {
        Assert.All(_sdk.GetExportedTypes(), type => Assert.StartsWith("Tapsi.Ripple", type.Namespace, StringComparison.Ordinal));
    }

    [Fact]
    public void ThePackageReferencesOnlyTheBaseClassLibrary()
    {
        var references = _sdk.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.All(references, name => Assert.True(
            name.StartsWith("System", StringComparison.Ordinal) || name is "mscorlib" or "netstandard",
            $"unexpected reference: {name}"));
    }
}
