using System.Collections.Generic;

namespace Tapsi.Ripple.Events;

/// <summary>Payload for product clicked event.</summary>
public sealed record ProductClickedPayload
{
    /// <summary>The product that was clicked.</summary>
    public required Product Product { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product viewed event.</summary>
public sealed record ProductViewedPayload
{
    /// <summary>The product that was viewed.</summary>
    public required Product Product { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product shared event.</summary>
public sealed record ProductSharedPayload
{
    /// <summary>Platform shared to (e.g., "Twitter", "Email", "WhatsApp").</summary>
    public string? SharingMethod { get; init; }

    /// <summary>User-generated message attached to the share.</summary>
    public string? Message { get; init; }

    /// <summary>Recipient identifier if shared directly.</summary>
    public string? Recipient { get; init; }

    /// <summary>The product that was shared.</summary>
    public required Product Product { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product wishlist events (add/remove).</summary>
public sealed record ProductWishlistPayload
{
    /// <summary>The unique identifier for the user's wishlist.</summary>
    public string? WishlistId { get; init; }

    /// <summary>The UI location from where the product was added/removed.</summary>
    public string? Referrer { get; init; }

    /// <summary>The product being modified in the wishlist.</summary>
    public required Product Product { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for cart modification events (add/remove product).</summary>
public sealed record CartModificationPayload
{
    /// <summary>The cart being modified.</summary>
    public required Cart Cart { get; init; }

    /// <summary>The UI location from where the modification occurred.</summary>
    public string? Referrer { get; init; }

    /// <summary>The product being added or removed.</summary>
    public required Product Product { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product reviewed event.</summary>
public sealed record ProductReviewedPayload
{
    /// <summary>The product being reviewed.</summary>
    public required Product Product { get; init; }

    /// <summary>Unique identifier for the review.</summary>
    public required string ReviewId { get; init; }

    /// <summary>Numerical rating given.</summary>
    public required double Rating { get; init; }

    /// <summary>Summary/title of the review.</summary>
    public string? Title { get; init; }

    /// <summary>Body text of the review.</summary>
    public string? Body { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for cart viewed event.</summary>
public sealed record CartViewedPayload
{
    /// <summary>The cart being viewed.</summary>
    public required Cart Cart { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for cart emptied event.</summary>
public sealed record CartEmptiedPayload
{
    /// <summary>The cart being emptied.</summary>
    public required Cart Cart { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for products searched event.</summary>
public sealed record ProductsSearchedPayload
{
    /// <summary>The raw text query submitted by the user.</summary>
    public required string Query { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product list viewed event.</summary>
public sealed record ProductListViewedPayload
{
    /// <summary>Unique identifier for the product list/grid.</summary>
    public string? ListId { get; init; }

    /// <summary>The category being viewed, if applicable.</summary>
    public Category? Category { get; init; }

    /// <summary>Pagination state of the list.</summary>
    public Pagination? Pagination { get; init; }

    /// <summary>The products currently visible in the list.</summary>
    public required IReadOnlyList<Product> Products { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for product list filtered event.</summary>
public sealed record ProductListFilteredPayload
{
    /// <summary>Unique identifier for the product list being filtered.</summary>
    public string? ListId { get; init; }

    /// <summary>The active category context.</summary>
    public Category? Category { get; init; }

    /// <summary>The active filters applied.</summary>
    public required IReadOnlyList<Filter> Filters { get; init; }

    /// <summary>The active sorting parameters applied.</summary>
    public required IReadOnlyList<Sort> Sorts { get; init; }

    /// <summary>The resulting products after filtering/sorting.</summary>
    public required IReadOnlyList<Product> Products { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}
