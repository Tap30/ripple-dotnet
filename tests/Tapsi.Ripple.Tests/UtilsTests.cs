using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Tapsi.Ripple.Tests;

public partial class UtilsTests
{
    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$", RegexOptions.IgnoreCase)]
    private static partial Regex UuidV4();

    // random() = 0 gives the lower bound, random() just below 1 gives the upper bound (exclusive).
    private static (double Low, double High) Range(int attempt, double min, double max, double factor) =>
        (Backoff.Calculate(attempt, min, max, factor, () => 0), Backoff.Calculate(attempt, min, max, factor, () => 0.999999));

    [RefFact("utils", 1)]
    public void CalculatesBackoffForAttemptZero()
    {
        var (low, high) = Range(0, 1000, 360000, 2);

        Assert.Equal(1000, low);
        Assert.InRange(high, 1000, 1999.999);
    }

    [RefFact("utils", 2)]
    public void CalculatesBackoffForAttemptOne()
    {
        var (low, high) = Range(1, 1000, 360000, 2);

        Assert.Equal(2000, low);
        Assert.InRange(high, 2000, 2999.999);
    }

    [RefFact("utils", 3)]
    public void CalculatesBackoffForAttemptTwo()
    {
        var (low, high) = Range(2, 1000, 360000, 2);

        Assert.Equal(4000, low);
        Assert.InRange(high, 4000, 4999.999);
    }

    [RefFact("utils", 4)]
    public void CalculatesBackoffForAttemptThree()
    {
        var (low, high) = Range(3, 1000, 360000, 2);

        Assert.Equal(8000, low);
        Assert.InRange(high, 8000, 8999.999);
    }

    [RefFact("utils", 5)]
    public void CapsExponentialAtMaxDelay()
    {
        var (low, high) = Range(20, 1000, 5000, 2);

        Assert.Equal(5000, low);
        Assert.InRange(high, 5000, 5999.999);
    }

    [RefFact("utils", 6)]
    public void RespectsCustomMinDelay()
    {
        var (low, high) = Range(0, 500, 360000, 2);

        Assert.Equal(500, low);
        Assert.InRange(high, 500, 1499.999);
    }

    [RefFact("utils", 7)]
    public void RespectsCustomBackoffFactor()
    {
        var (low, high) = Range(1, 1000, 360000, 3);

        Assert.Equal(3000, low);
        Assert.InRange(high, 3000, 3999.999);
    }

    [RefFact("utils", 8)]
    public void IncludesJitterInCalculation()
    {
        var random = new Random(42);
        var results = Enumerable.Range(0, 100).Select(_ => Backoff.Calculate(0, 1000, 360000, 2, random.NextDouble)).ToHashSet();

        Assert.True(results.Count > 1);
    }

    [RefFact("utils", 9)]
    public void FollowsExponentialFormula()
    {
        Assert.Equal(1000, Backoff.Calculate(0, 1000, 360000, 2, () => 0));
        Assert.Equal(2000, Backoff.Calculate(1, 1000, 360000, 2, () => 0));
        Assert.Equal(4000, Backoff.Calculate(2, 1000, 360000, 2, () => 0));
    }

    [RefFact("utils", 10)]
    public void DelayReturnsAnIncompleteTask()
    {
        var time = new FakeTimeProvider();

        var task = Backoff.DelayAsync(50, time, CancellationToken.None);

        Assert.False(task.IsCompleted);
    }

    [RefFact("utils", 11)]
    public async Task DelayResolvesAfterDelay()
    {
        var time = new FakeTimeProvider();
        var resolved = false;

        var task = Backoff.DelayAsync(10, time, CancellationToken.None).ContinueWith(_ => resolved = true, TaskScheduler.Default);

        Assert.False(resolved);

        time.Advance(TimeSpan.FromMilliseconds(20));
        await task;

        Assert.True(resolved);
    }

    [RefFact("utils", 12)]
    public async Task DelayWorksWithFakeTimers()
    {
        var time = new FakeTimeProvider();
        var resolved = false;

        var task = Backoff.DelayAsync(1000, time, CancellationToken.None).ContinueWith(_ => resolved = true, TaskScheduler.Default);

        Assert.False(resolved);

        time.Advance(TimeSpan.FromMilliseconds(1000));
        await task;

        Assert.True(resolved);
    }

    [RefFact("utils", 13)]
    public async Task DelayRejectsWhenTokenIsAlreadyCancelled()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Backoff.DelayAsync(100, new FakeTimeProvider(), source.Token));
    }

    [RefFact("utils", 14)]
    public async Task DelayCancelsWhenTokenIsCancelled()
    {
        using var source = new CancellationTokenSource();
        var task = Backoff.DelayAsync(100, new FakeTimeProvider(), source.Token);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [RefFact("utils", 15)]
    public void GeneratesAStringInValidUuidV4Format()
    {
        Assert.Matches(UuidV4(), IdGenerator.Generate());
    }

    [RefFact("utils", 16)]
    public void GeneratesUniqueUuids()
    {
        var ids = new HashSet<string> { IdGenerator.Generate(), IdGenerator.Generate() };

        Assert.Equal(2, ids.Count);
    }
}
