using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class MetadataManagerTests
{
    [RefFact("metadata-manager", 1)]
    public void SetsMetadataValue()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");

        Assert.Equal(new Dictionary<string, object?> { ["userId"] = "123" }, manager.GetAll());
    }

    [RefFact("metadata-manager", 2)]
    public void SetsMultipleMetadataValues()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");
        manager.Set("sessionId", "abc");

        Assert.Equal(new Dictionary<string, object?> { ["userId"] = "123", ["sessionId"] = "abc" }, manager.GetAll());
    }

    [RefFact("metadata-manager", 3)]
    public void OverwritesExistingMetadataValue()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");
        manager.Set("userId", "456");

        Assert.Equal(new Dictionary<string, object?> { ["userId"] = "456" }, manager.GetAll());
    }

    [RefFact("metadata-manager", 4)]
    public void ReturnsNullWhenNoMetadataSet()
    {
        Assert.Null(new MetadataManager().GetAll());
    }

    [RefFact("metadata-manager", 5)]
    public void ReturnsAllMetadata()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");
        manager.Set("sessionId", "abc");

        Assert.Equal(new Dictionary<string, object?> { ["userId"] = "123", ["sessionId"] = "abc" }, manager.GetAll());
    }

    [RefFact("metadata-manager", 6)]
    public void ReturnsAFrozenCachedSnapshot()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");

        var first = manager.GetAll();
        var second = manager.GetAll();

        Assert.Same(first, second);
        Assert.True(((IDictionary<string, object?>)first!).IsReadOnly);
    }

    [RefFact("metadata-manager", 7)]
    public void InvalidatesCacheOnSet()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");

        var before = manager.GetAll();

        manager.Set("sessionId", "abc");

        var after = manager.GetAll();

        Assert.NotSame(before, after);
        Assert.Equal(new Dictionary<string, object?> { ["userId"] = "123", ["sessionId"] = "abc" }, after);
    }

    [RefFact("metadata-manager", 8)]
    public void IsEmptyWhenNoMetadataSet()
    {
        Assert.True(new MetadataManager().IsEmpty);
    }

    [RefFact("metadata-manager", 9)]
    public void IsNotEmptyWhenMetadataIsSet()
    {
        var manager = new MetadataManager();

        manager.Set("userId", "123");

        Assert.False(manager.IsEmpty);
    }

    [RefFact("kt-metadata", 1)]
    public void StartsEmptyAndReturnsCachedImmutableSnapshots()
    {
        var manager = new MetadataManager();

        Assert.True(manager.IsEmpty);

        manager.Set("one", 1);

        var first = manager.GetAll();
        var second = manager.GetAll();

        Assert.Equal(new Dictionary<string, object?> { ["one"] = 1 }, first);
        Assert.Same(first, second);
        Assert.False(manager.IsEmpty);
    }

    [RefFact("kt-metadata", 2)]
    public void SnapshotChangesAfterMutationAndClear()
    {
        var manager = new MetadataManager();

        manager.Set("one", 1);

        var before = manager.GetAll();

        manager.Set("two", 2);

        var after = manager.GetAll();

        Assert.Equal(new Dictionary<string, object?> { ["one"] = 1 }, before);
        Assert.Equal(new Dictionary<string, object?> { ["one"] = 1, ["two"] = 2 }, after);

        manager.Clear();

        // Per the contract (and TypeScript), an empty manager returns null rather than an empty map.
        Assert.Null(manager.GetAll());
        Assert.True(manager.IsEmpty);
    }

    [RefFact("kt-metadata", 3)]
    public async Task SupportsConcurrentWrites()
    {
        var manager = new MetadataManager();

        await Task.WhenAll(Enumerable.Range(0, 100).Select(index => Task.Run(() => manager.Set($"key-{index}", index))));

        Assert.Equal(100, manager.GetAll()!.Count);
    }

    [Fact]
    public void ExposesAJsonSnapshotThatIsCachedAndInvalidated()
    {
        var manager = new MetadataManager();

        Assert.Null(manager.GetJsonSnapshot());

        manager.Set("name", "ripple");
        manager.Set("nothing", null);
        manager.Set("nested", new { a = 1 });

        var first = manager.GetJsonSnapshot();

        Assert.Same(first, manager.GetJsonSnapshot());
        Assert.Equal("ripple", first!["name"].GetString());
        Assert.Equal(JsonValueKind.Null, first["nothing"].ValueKind);
        Assert.Equal(1, first["nested"].GetProperty("a").GetInt32());

        manager.Set("other", 2);

        Assert.NotSame(first, manager.GetJsonSnapshot());

        manager.Clear();

        Assert.Null(manager.GetJsonSnapshot());
    }

    [Fact]
    public void RejectsEmptyKeysAndUnserializableValues()
    {
        var manager = new MetadataManager();

        Assert.Throws<ArgumentException>(() => manager.Set(string.Empty, "x"));
        Assert.Throws<ArgumentException>(() => manager.Set("pointer", new IntPtr(1)));
        Assert.True(manager.IsEmpty);
    }
}
