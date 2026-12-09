using System;
using Tapsi.Ripple.Adapters;

namespace Tapsi.Ripple.Telemetry;

/// <summary>Invokes user hooks so that a failing hook can never break the SDK.</summary>
internal static class HookInvoker
{
    internal static void Invoke<T>(Action<T>? hook, T info, ILoggerAdapter logger, string hookName)
    {
        if (hook is null)
        {
            return;
        }

        try
        {
            hook(info);
        }
        catch (Exception ex)
        {
            logger.Error($"Telemetry hook {hookName} threw", ex.Message);
        }
    }
}
