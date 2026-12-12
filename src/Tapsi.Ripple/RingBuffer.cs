using System;
using System.Diagnostics.CodeAnalysis;

namespace Tapsi.Ripple;

/// <summary>
/// A fixed-capacity FIFO ring buffer with O(1) enqueue and dequeue. When full, enqueueing evicts the oldest
/// element. Not thread-safe: callers synchronize access.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal sealed class RingBuffer<T>
{
    private readonly T?[] _items;
    private readonly int _capacity;
    private int _head;

    internal RingBuffer(int capacity)
    {
        if (capacity < 1)
        {
            throw new ArgumentException("Buffer capacity must be at least 1", nameof(capacity));
        }

        _capacity = capacity;
        _items = new T?[capacity];
    }

    /// <summary>Gets the number of elements in the buffer.</summary>
    internal int Count { get; private set; }

    /// <summary>Gets a value indicating whether the buffer is empty.</summary>
    internal bool IsEmpty => Count == 0;

    /// <summary>Adds an element, evicting the oldest one when the buffer is full.</summary>
    internal void Enqueue(T value)
    {
        var tail = (_head + Count) % _capacity;

        _items[tail] = value;

        if (Count == _capacity)
        {
            _head = (_head + 1) % _capacity;
        }
        else
        {
            Count++;
        }
    }

    /// <summary>Removes and returns the oldest element.</summary>
    internal bool TryDequeue([MaybeNullWhen(false)] out T value)
    {
        if (Count == 0)
        {
            value = default;

            return false;
        }

        value = _items[_head]!;
        _items[_head] = default;
        _head = (_head + 1) % _capacity;
        Count--;

        return true;
    }

    /// <summary>Returns the elements from oldest to newest without modifying the buffer.</summary>
    internal T[] ToArray()
    {
        var result = new T[Count];

        for (var i = 0; i < Count; i++)
        {
            result[i] = _items[(_head + i) % _capacity]!;
        }

        return result;
    }

    /// <summary>Replaces the contents, keeping only the newest elements when there are more than the capacity.</summary>
    internal void FromArray(ReadOnlySpan<T> items)
    {
        Clear();

        var start = items.Length > _capacity ? items.Length - _capacity : 0;

        for (var i = start; i < items.Length; i++)
        {
            _items[Count] = items[i];
            Count++;
        }
    }

    /// <summary>Removes every element.</summary>
    internal void Clear()
    {
        Array.Clear(_items);
        _head = 0;
        Count = 0;
    }
}
