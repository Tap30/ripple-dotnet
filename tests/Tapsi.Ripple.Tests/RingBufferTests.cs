using System;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class RingBufferTests
{
    private static RingBuffer<int> Create(int capacity) => new(capacity);

    private static int[] Fill(RingBuffer<int> buffer, params int[] values)
    {
        foreach (var value in values)
        {
            buffer.Enqueue(value);
        }

        return values;
    }

    private static int? Dequeue(RingBuffer<int> buffer) => buffer.TryDequeue(out var value) ? value : null;

    [RefFact("buffer", 1)]
    public void ThrowsIfCapacityIsLessThanOne()
    {
        Assert.Contains("Buffer capacity must be at least 1", Assert.Throws<ArgumentException>(() => Create(0)).Message);
        Assert.Contains("Buffer capacity must be at least 1", Assert.Throws<ArgumentException>(() => Create(-1)).Message);
    }

    [RefFact("buffer", 2)]
    public void CreatesBufferWithGivenCapacity()
    {
        var buffer = Create(5);

        Assert.Equal(0, buffer.Count);
        Assert.True(buffer.IsEmpty);
    }

    [RefFact("buffer", 3)]
    public void AddsElementToEmptyBuffer()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);

        Assert.Equal(1, buffer.Count);
        Assert.False(buffer.IsEmpty);
    }

    [RefFact("buffer", 4)]
    public void AddsMultipleElements()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2, 3);

        Assert.Equal(3, buffer.Count);
    }

    [RefFact("buffer", 5)]
    public void EnqueueMaintainsFifoOrder()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2, 3);

        Assert.Equal([1, 2, 3], buffer.ToArray());
    }

    [RefFact("buffer", 6)]
    public void EvictsOldestElementWhenAtCapacity()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3, 4);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([2, 3, 4], buffer.ToArray());
    }

    [RefFact("buffer", 7)]
    public void EvictsMultipleOldestElementsAsMoreAreAdded()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3, 4, 5);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([3, 4, 5], buffer.ToArray());
    }

    [RefFact("buffer", 8)]
    public void WorksWithCapacityOfOne()
    {
        var buffer = Create(1);

        buffer.Enqueue(1);
        Assert.Equal([1], buffer.ToArray());

        buffer.Enqueue(2);
        Assert.Equal([2], buffer.ToArray());
        Assert.Equal(1, buffer.Count);
    }

    [RefFact("buffer", 9)]
    public void DequeueReturnsNothingForEmptyBuffer()
    {
        var buffer = Create(5);

        Assert.False(buffer.TryDequeue(out _));
    }

    [RefFact("buffer", 10)]
    public void DequeueRemovesAndReturnsFirstElement()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2);

        Assert.Equal(1, Dequeue(buffer));
        Assert.Equal(1, buffer.Count);
    }

    [RefFact("buffer", 11)]
    public void DequeueMaintainsFifoOrder()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2, 3);

        Assert.Equal(1, Dequeue(buffer));
        Assert.Equal(2, Dequeue(buffer));
        Assert.Equal(3, Dequeue(buffer));
    }

    [RefFact("buffer", 12)]
    public void HandlesSingleElement()
    {
        var buffer = Create(5);

        buffer.Enqueue(42);

        Assert.Equal(42, Dequeue(buffer));
        Assert.True(buffer.IsEmpty);
    }

    [RefFact("buffer", 13)]
    public void ReturnsNothingAfterAllElementsDequeued()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        buffer.TryDequeue(out _);

        Assert.Null(Dequeue(buffer));
    }

    [RefFact("buffer", 14)]
    public void DequeuesCorrectlyAfterEviction()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3, 4);

        Assert.Equal(2, Dequeue(buffer));
        Assert.Equal(3, Dequeue(buffer));
        Assert.Equal(4, Dequeue(buffer));
        Assert.Null(Dequeue(buffer));
    }

    [RefFact("buffer", 15)]
    public void ToArrayReturnsEmptyArrayForEmptyBuffer()
    {
        Assert.Empty(Create(5).ToArray());
    }

    [RefFact("buffer", 16)]
    public void ToArrayReturnsAllElementsInOrder()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2, 3);

        Assert.Equal([1, 2, 3], buffer.ToArray());
    }

    [RefFact("buffer", 17)]
    public void ToArrayDoesNotModifyBuffer()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2);
        buffer.ToArray();

        Assert.Equal(2, buffer.Count);
    }

    [RefFact("buffer", 18)]
    public void ToArrayWorksWithComplexTypes()
    {
        var buffer = new RingBuffer<(int Id, string Name)>(5);

        buffer.Enqueue((1, "a"));
        buffer.Enqueue((2, "b"));

        Assert.Equal([(1, "a"), (2, "b")], buffer.ToArray());
    }

    [RefFact("buffer", 19)]
    public void ToArrayReturnsCorrectOrderAfterWraparound()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3);
        buffer.TryDequeue(out _);
        buffer.Enqueue(4);

        Assert.Equal([2, 3, 4], buffer.ToArray());
    }

    [RefFact("buffer", 20)]
    public void FromArrayPopulatesEmptyBuffer()
    {
        var buffer = Create(5);

        buffer.FromArray([1, 2, 3]);

        Assert.Equal([1, 2, 3], buffer.ToArray());
        Assert.Equal(3, buffer.Count);
    }

    [RefFact("buffer", 21)]
    public void FromArrayClearsExistingBuffer()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2);
        buffer.FromArray([3, 4]);

        Assert.Equal([3, 4], buffer.ToArray());
        Assert.Equal(2, buffer.Count);
    }

    [RefFact("buffer", 22)]
    public void FromArrayHandlesEmptyArray()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        buffer.FromArray([]);

        Assert.True(buffer.IsEmpty);
    }

    [RefFact("buffer", 23)]
    public void FromArrayMaintainsOrderFromArray()
    {
        var buffer = new RingBuffer<string>(5);

        buffer.FromArray(["a", "b", "c"]);

        Assert.True(buffer.TryDequeue(out var first));
        Assert.True(buffer.TryDequeue(out var second));
        Assert.True(buffer.TryDequeue(out var third));
        Assert.Equal(["a", "b", "c"], [first, second, third]);
    }

    [RefFact("buffer", 24)]
    public void FromArrayTruncatesToCapacityKeepingNewestItems()
    {
        var buffer = Create(3);

        buffer.FromArray([1, 2, 3, 4, 5]);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([3, 4, 5], buffer.ToArray());
    }

    [RefFact("buffer", 25)]
    public void ClearsEmptyBuffer()
    {
        var buffer = Create(5);

        buffer.Clear();

        Assert.True(buffer.IsEmpty);
        Assert.Equal(0, buffer.Count);
    }

    [RefFact("buffer", 26)]
    public void ClearRemovesAllElements()
    {
        var buffer = Create(5);

        Fill(buffer, 1, 2, 3);
        buffer.Clear();

        Assert.True(buffer.IsEmpty);
        Assert.Equal(0, buffer.Count);
        Assert.Empty(buffer.ToArray());
    }

    [RefFact("buffer", 27)]
    public void AllowsEnqueueAfterClear()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        buffer.Clear();
        buffer.Enqueue(2);

        Assert.Equal(1, buffer.Count);
        Assert.Equal(2, Dequeue(buffer));
    }

    [RefFact("buffer", 28)]
    public void SizeIsZeroForEmptyBuffer()
    {
        Assert.Equal(0, Create(5).Count);
    }

    [RefFact("buffer", 29)]
    public void TracksSizeCorrectly()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        Assert.Equal(1, buffer.Count);

        buffer.Enqueue(2);
        Assert.Equal(2, buffer.Count);

        buffer.TryDequeue(out _);
        Assert.Equal(1, buffer.Count);

        buffer.TryDequeue(out _);
        Assert.Equal(0, buffer.Count);
    }

    [RefFact("buffer", 30)]
    public void SizeDoesNotExceedCapacity()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3, 4, 5);

        Assert.Equal(3, buffer.Count);
    }

    [RefFact("buffer", 31)]
    public void IsEmptyForEmptyBuffer()
    {
        Assert.True(Create(5).IsEmpty);
    }

    [RefFact("buffer", 32)]
    public void IsNotEmptyForNonEmptyBuffer()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);

        Assert.False(buffer.IsEmpty);
    }

    [RefFact("buffer", 33)]
    public void IsEmptyAfterClearing()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        buffer.Clear();

        Assert.True(buffer.IsEmpty);
    }

    [RefFact("buffer", 34)]
    public void IsEmptyAfterDequeuingAll()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        buffer.TryDequeue(out _);

        Assert.True(buffer.IsEmpty);
    }

    [RefFact("buffer", 35)]
    public void HandlesAlternatingEnqueueAndDequeue()
    {
        var buffer = Create(5);

        buffer.Enqueue(1);
        Assert.Equal(1, Dequeue(buffer));
        buffer.Enqueue(2);
        Assert.Equal(2, Dequeue(buffer));
        buffer.Enqueue(3);
        Assert.Equal(3, Dequeue(buffer));
    }

    [RefFact("buffer", 36)]
    public void HandlesFillDrainRefillCycle()
    {
        var buffer = Create(3);

        Fill(buffer, 1, 2, 3);
        Assert.Equal(1, Dequeue(buffer));
        Assert.Equal(2, Dequeue(buffer));
        Assert.Equal(3, Dequeue(buffer));

        Fill(buffer, 4, 5, 6);

        Assert.Equal([4, 5, 6], buffer.ToArray());
    }

    [RefFact("buffer", 37)]
    public void HandlesLargeNumberOfElementsWithEviction()
    {
        const int capacity = 100;
        const int count = 10_000;
        var buffer = Create(capacity);

        for (var i = 0; i < count; i++)
        {
            buffer.Enqueue(i);
        }

        Assert.Equal(capacity, buffer.Count);

        var array = buffer.ToArray();

        Assert.Equal(count - capacity, array[0]);
        Assert.Equal(count - 1, array[capacity - 1]);
    }

    [RefFact("buffer", 38)]
    public void WorksWithDifferentTypes()
    {
        var strings = new RingBuffer<string>(5);
        strings.Enqueue("hello");
        Assert.True(strings.TryDequeue(out var text));
        Assert.Equal("hello", text);

        var objects = new RingBuffer<object>(5);
        objects.Enqueue(new { Name = "test" });
        Assert.True(objects.TryDequeue(out var item));
        Assert.Equal(new { Name = "test" }, item);

        var bools = new RingBuffer<bool>(5);
        bools.Enqueue(true);
        Assert.True(bools.TryDequeue(out var flag));
        Assert.True(flag);
    }

    [RefFact("buffer", 39)]
    public void WrapsAroundMultipleTimes()
    {
        var buffer = Create(3);

        for (var i = 0; i < 10; i++)
        {
            buffer.Enqueue(i);
        }

        Assert.Equal([7, 8, 9], buffer.ToArray());
    }
}
