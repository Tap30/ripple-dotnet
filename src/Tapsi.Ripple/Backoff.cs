using System;
using System.Threading;
using System.Threading.Tasks;

namespace Tapsi.Ripple;

/// <summary>Exponential backoff with jitter.</summary>
internal static class Backoff
{
    /// <summary>The maximum random jitter added to every delay, in milliseconds.</summary>
    internal const double JitterMilliseconds = 1000;

    /// <summary>
    /// Calculates <c>min(minDelay * backoffFactor^attempt, maxDelay) + jitter</c> in milliseconds, where jitter is
    /// <c>random() * 1000</c>.
    /// </summary>
    /// <param name="attempt">The zero-based retry attempt.</param>
    /// <param name="minDelayMs">The delay before the first retry, in milliseconds.</param>
    /// <param name="maxDelayMs">The maximum delay before jitter, in milliseconds.</param>
    /// <param name="backoffFactor">The multiplier applied per attempt.</param>
    /// <param name="random">A source of numbers in [0, 1).</param>
    /// <returns>The delay in milliseconds.</returns>
    internal static double Calculate(int attempt, double minDelayMs, double maxDelayMs, double backoffFactor, Func<double> random)
    {
        var exponential = Math.Min(minDelayMs * Math.Pow(backoffFactor, attempt), maxDelayMs);

        return exponential + (random() * JitterMilliseconds);
    }

    /// <summary>Waits for the given delay on <paramref name="timeProvider"/>, ending early with <see cref="OperationCanceledException"/>.</summary>
    /// <param name="delayMs">The delay in milliseconds.</param>
    /// <param name="timeProvider">The clock that measures the delay.</param>
    /// <param name="cancellationToken">Cancels the delay.</param>
    /// <returns>A task that completes when the delay elapses.</returns>
    internal static Task DelayAsync(double delayMs, TimeProvider timeProvider, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(delayMs), timeProvider, cancellationToken);
}
