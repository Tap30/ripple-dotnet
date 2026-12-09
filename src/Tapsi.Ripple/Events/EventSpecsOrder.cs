using System.Collections.Generic;

namespace Tapsi.Ripple.Events;

/// <summary>Payload for checkout started event.</summary>
public sealed record CheckoutStartedPayload
{
    /// <summary>The checkout session details.</summary>
    public required Checkout Checkout { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for checkout step events (viewed/completed).</summary>
public sealed record CheckoutStepPayload
{
    /// <summary>The checkout session details at this step.</summary>
    public required Checkout Checkout { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order completed event.</summary>
public sealed record OrderCompletedPayload
{
    /// <summary>The finalized order details.</summary>
    public required Order Order { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order failed event.</summary>
public sealed record OrderFailedPayload
{
    /// <summary>The order that failed to process.</summary>
    public required Order Order { get; init; }

    /// <summary>Detailed reason for the failure.</summary>
    public required string Reason { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order cancelled event.</summary>
public sealed record OrderCancelledPayload
{
    /// <summary>The order being cancelled.</summary>
    public required Order Order { get; init; }

    /// <summary>Who cancelled the order (e.g., "customer", "admin", "system").</summary>
    public string? Issuer { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order shipped event.</summary>
public sealed record OrderShippedPayload
{
    /// <summary>The order that was shipped.</summary>
    public required Order Order { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order product fulfilled event.</summary>
public sealed record OrderProductFulfilledPayload
{
    /// <summary>The overall order.</summary>
    public required Order Order { get; init; }

    /// <summary>The specific product within the order that was fulfilled.</summary>
    public required Product Product { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order refunded event.</summary>
public sealed record OrderRefundedPayload
{
    /// <summary>The order that was refunded.</summary>
    public required Order Order { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order product returned event.</summary>
public sealed record OrderProductReturnedPayload
{
    /// <summary>The order containing the returned product.</summary>
    public required Order Order { get; init; }

    /// <summary>The specific product being returned.</summary>
    public required Product Product { get; init; }

    /// <summary>Reason for return (e.g., "Defective", "Wrong Size").</summary>
    public required string Reason { get; init; }

    /// <summary>How the customer was refunded (e.g., "Store Credit").</summary>
    public string? RefundMethod { get; init; }

    /// <summary>The monetary value of the return.</summary>
    public required Money TotalReturnedValue { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order updated event.</summary>
public sealed record OrderUpdatedPayload
{
    /// <summary>The updated order details.</summary>
    public required Order Order { get; init; }

    /// <summary>The reason for the update.</summary>
    public string? Reason { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order fulfillment status updated event.</summary>
public sealed record OrderFulfillmentStatusUpdatedPayload
{
    /// <summary>The order undergoing a status change.</summary>
    public required Order Order { get; init; }

    /// <summary>The previous fulfillment status.</summary>
    public string? PreviousStatus { get; init; }

    /// <summary>The new fulfillment status.</summary>
    public required string NewStatus { get; init; }

    /// <summary>The reason for the status change, if applicable.</summary>
    public string? Reason { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for order reviewed event.</summary>
public sealed record OrderReviewedPayload
{
    /// <summary>The order being reviewed.</summary>
    public required Order Order { get; init; }

    /// <summary>Unique identifier for the submitted review.</summary>
    public required string ReviewId { get; init; }

    /// <summary>The numerical rating given by the user (e.g., 1 to 5).</summary>
    public required double Rating { get; init; }

    /// <summary>The title or summary of the review.</summary>
    public string? Title { get; init; }

    /// <summary>The full text body of the review.</summary>
    public string? Body { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}
