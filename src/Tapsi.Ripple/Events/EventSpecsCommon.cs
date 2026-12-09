using System.Collections.Generic;

namespace Tapsi.Ripple.Events;

/// <summary>Represents a physical address.</summary>
public sealed record Address
{
    /// <summary>Complete formatted address.</summary>
    public required string FullAddress { get; init; }

    /// <summary>City name.</summary>
    public required string City { get; init; }

    /// <summary>Geographical coordinates.</summary>
    public GeoLocation? Location { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Application state values. - <c>"opened"</c> — The application has been opened. - <c>"closed"</c> — The application has been closed. - <c>"foreground"</c> — The application moved to foreground. **@deprecated** No longer auto-tracked by the browser SDK. Use programmatically if needed. - <c>"background"</c> — The application moved to background. **@deprecated** No longer auto-tracked by the browser SDK. Use programmatically if needed.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Tapsi.Ripple.Json.CamelCaseEnumConverter))]
public enum AppState
{
    /// <summary>The <c>opened</c> value.</summary>
    Opened,

    /// <summary>The <c>closed</c> value.</summary>
    Closed,

    /// <summary>The <c>foreground</c> value.</summary>
    Foreground,

    /// <summary>The <c>background</c> value.</summary>
    Background,
}

/// <summary>Represents marketing campaign parameters (usually parsed from UTMs).</summary>
public sealed record Campaign
{
    /// <summary>The referrer or entity sending the traffic (utm_source).</summary>
    public required string Source { get; init; }

    /// <summary>The marketing medium (utm_medium).</summary>
    public required string Medium { get; init; }

    /// <summary>The specific campaign name (utm_campaign).</summary>
    public string? Name { get; init; }

    /// <summary>Identify the paid keywords (utm_term).</summary>
    public string? Term { get; init; }

    /// <summary>Differentiate similar content or links within the same ad (utm_content).</summary>
    public string? Content { get; init; }
}

/// <summary>Represents a shopping cart.</summary>
public sealed record Cart
{
    /// <summary>The unique identifier for the cart.</summary>
    public string? CartId { get; init; }

    /// <summary>The current list of products in the cart.</summary>
    public required IReadOnlyList<Product> Products { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents a product category.</summary>
public sealed record Category
{
    /// <summary>Unique category identifier.</summary>
    public required string Id { get; init; }

    /// <summary>Human-readable category name.</summary>
    public string? Title { get; init; }
}

/// <summary>Represents a gamification challenge.</summary>
public sealed record Challenge
{
    /// <summary>Unique identifier for the challenge.</summary>
    public required string ChallengeId { get; init; }

    /// <summary>Human-readable title of the challenge.</summary>
    public string? ChallengeTitle { get; init; }

    /// <summary>Category grouping for the challenge.</summary>
    public Category? Category { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents an active checkout session.</summary>
public sealed record Checkout
{
    /// <summary>Unique checkout session identifier.</summary>
    public string? CheckoutId { get; init; }

    /// <summary>Order details populated so far (excludes finalized IDs).</summary>
    public required CheckoutOrder Order { get; init; }

    /// <summary>Current step in the checkout funnel (e.g., "2" or "shipping").</summary>
    public required string Step { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>An order snapshot taken during checkout (an order without its identifiers).</summary>
public sealed record CheckoutOrder
{
    /// <summary>Associated cart identifier.</summary>
    public string? CartId { get; init; }

    /// <summary>Final total value charged to the customer.</summary>
    public required Money TotalValue { get; init; }

    /// <summary>Total discount applied to the order.</summary>
    public Money? TotalDiscount { get; init; }

    /// <summary>Value of the order before taxes and shipping.</summary>
    public Money? SubtotalValue { get; init; }

    /// <summary>Tax amount applied.</summary>
    public Money? Tax { get; init; }

    /// <summary>Shipping details and costs.</summary>
    public Shipping? Shipping { get; init; }

    /// <summary>Method used for payment (e.g., "Credit Card", "PayPal").</summary>
    public string? PaymentMethod { get; init; }

    /// <summary>Incentives applied to this order.</summary>
    public IReadOnlyList<Incentive>? Incentives { get; init; }

    /// <summary>Array of products purchased.</summary>
    public required IReadOnlyList<Product> Products { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents a discount coupon.</summary>
public sealed record Coupon
{
    /// <summary>The string code applied by the user.</summary>
    public required string Code { get; init; }

    /// <summary>The monetary value discounted.</summary>
    public required Money Amount { get; init; }

    /// <summary>Internal ID of the coupon.</summary>
    public string? Id { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Key-value filter applied to a list.</summary>
public sealed record Filter
{
    /// <summary>The filter parameter key.</summary>
    public required string Key { get; init; }

    /// <summary>The filter parameter value.</summary>
    public required string Value { get; init; }
}

/// <summary>The Gender values.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Tapsi.Ripple.Json.CamelCaseEnumConverter))]
public enum Gender
{
    /// <summary>The <c>male</c> value.</summary>
    Male,

    /// <summary>The <c>female</c> value.</summary>
    Female,

    /// <summary>The <c>other</c> value.</summary>
    Other,
}

/// <summary>The GeoLocation type.</summary>
public sealed record GeoLocation
{
    /// <summary>Latitude coordinate.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("lat")]
    public required double Latitude { get; init; }

    /// <summary>Longitude coordinate.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("long")]
    public required double Longitude { get; init; }
}

/// <summary>Represents an incentive (e.g., loyalty points, cashback).</summary>
public sealed record Incentive
{
    /// <summary>Unique identifier for the incentive.</summary>
    public required string IncentiveId { get; init; }

    /// <summary>Human-readable title of the incentive.</summary>
    public string? IncentiveTitle { get; init; }

    /// <summary>Type of incentive (e.g., "cashback", "points").</summary>
    public required string Type { get; init; }

    /// <summary>The reward value associated with the incentive.</summary>
    public required Reward Reward { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents monetary values.</summary>
public sealed record Money
{
    /// <summary>The decimal value of the money.</summary>
    public required decimal Amount { get; init; }

    /// <summary>The ISO 4217 currency code (e.g., "USD").</summary>
    public required string Currency { get; init; }
}

/// <summary>Represents a finalized or processing order.</summary>
public sealed record Order
{
    /// <summary>Unique order identifier.</summary>
    public required string OrderId { get; init; }

    /// <summary>Associated checkout session identifier.</summary>
    public string? CheckoutId { get; init; }

    /// <summary>Payment gateway transaction ID.</summary>
    public string? TransactionId { get; init; }

    /// <summary>Associated cart identifier.</summary>
    public string? CartId { get; init; }

    /// <summary>Final total value charged to the customer.</summary>
    public required Money TotalValue { get; init; }

    /// <summary>Total discount applied to the order.</summary>
    public Money? TotalDiscount { get; init; }

    /// <summary>Value of the order before taxes and shipping.</summary>
    public Money? SubtotalValue { get; init; }

    /// <summary>Tax amount applied.</summary>
    public Money? Tax { get; init; }

    /// <summary>Shipping details and costs.</summary>
    public Shipping? Shipping { get; init; }

    /// <summary>Method used for payment (e.g., "Credit Card", "PayPal").</summary>
    public string? PaymentMethod { get; init; }

    /// <summary>Incentives applied to this order.</summary>
    public IReadOnlyList<Incentive>? Incentives { get; init; }

    /// <summary>Array of products purchased.</summary>
    public required IReadOnlyList<Product> Products { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Pagination details for list views.</summary>
public sealed record Pagination
{
    /// <summary>The current page number.</summary>
    public required int Page { get; init; }

    /// <summary>The number of items per page.</summary>
    public required int Limit { get; init; }
}

/// <summary>Represents a payment transaction.</summary>
public sealed record Payment
{
    /// <summary>Unique payment identifier.</summary>
    public required string PaymentId { get; init; }

    /// <summary>Payment gateway used.</summary>
    public string? Gateway { get; init; }

    /// <summary>Method of payment (e.g., "credit_card").</summary>
    public required string Method { get; init; }

    /// <summary>Amount processed in this payment.</summary>
    public required Money Value { get; init; }

    /// <summary>The order associated with this payment.</summary>
    public Order? Order { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents an individual purchasable item.</summary>
public sealed record Product
{
    /// <summary>Unique product identifier.</summary>
    public required string ProductId { get; init; }

    /// <summary>Name of the product.</summary>
    public string? ProductTitle { get; init; }

    /// <summary>Primary category of the product.</summary>
    public Category? Category { get; init; }

    /// <summary>Stock Keeping Unit identifier.</summary>
    public string? SkuId { get; init; }

    /// <summary>Manufacturer or seller.</summary>
    public string? Vendor { get; init; }

    /// <summary>Current selling price of a single unit.</summary>
    public required Money Price { get; init; }

    /// <summary>Discount applied to this specific product.</summary>
    public Money? Discount { get; init; }

    /// <summary>Number of items.</summary>
    public int? Quantity { get; init; }

    /// <summary>The index position of the product in a list/grid.</summary>
    public int? Position { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents a referral object.</summary>
public sealed record Referral
{
    /// <summary>The unique referral code used.</summary>
    public required string ReferralCode { get; init; }

    /// <summary>The ID of the user who owns the referral code.</summary>
    public string? ReferrerId { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Represents an incentive reward value.</summary>
public sealed record Reward
{
    /// <summary>The numerical amount of the reward.</summary>
    public required decimal Amount { get; init; }

    /// <summary>The unit of the reward (e.g., "points", "dollars").</summary>
    public required string Unit { get; init; }
}

/// <summary>Represents shipping details for an order.</summary>
public sealed record Shipping
{
    /// <summary>Cost of shipping.</summary>
    public required Money Price { get; init; }

    /// <summary>Shipping method name (e.g., "Standard", "Next Day").</summary>
    public required string Method { get; init; }

    /// <summary>Where the shipment originates.</summary>
    public Address? Origin { get; init; }

    /// <summary>Where the shipment is going.</summary>
    public required Address Destination { get; init; }

    /// <summary>Estimated arrival information.</summary>
    public ShippingArrival? Arrival { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>The ShippingArrival type.</summary>
public sealed record ShippingArrival
{
    /// <summary>Exact UNIX timestamp in milliseconds for expected arrival.</summary>
    public long? AbsoluteArriveAt { get; init; }

    /// <summary>Time window for arrival [start, end] in UNIX timestamp milliseconds.</summary>
    public IReadOnlyList<long>? RangeArriveAt { get; init; }
}

/// <summary>Sorting parameter applied to a list.</summary>
public sealed record Sort
{
    /// <summary>The sorting parameter key.</summary>
    public required string Key { get; init; }

    /// <summary>The sorting direction.</summary>
    public required SortDirection Value { get; init; }
}

/// <summary>The SortDirection values.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Tapsi.Ripple.Json.CamelCaseEnumConverter))]
public enum SortDirection
{
    /// <summary>The <c>asc</c> value.</summary>
    Asc,

    /// <summary>The <c>dsc</c> value.</summary>
    Dsc,
}

/// <summary>User profile attributes.</summary>
public sealed record UserTraits
{
    /// <summary>User's first name.</summary>
    public string? FirstName { get; init; }

    /// <summary>User's last name.</summary>
    public string? LastName { get; init; }

    /// <summary>User's full name.</summary>
    public string? FullName { get; init; }

    /// <summary>User's chosen username.</summary>
    public string? Username { get; init; }

    /// <summary>User's age.</summary>
    public int? Age { get; init; }

    /// <summary>User's email address.</summary>
    public string? Email { get; init; }

    /// <summary>User's phone number.</summary>
    public string? Phone { get; init; }

    /// <summary>User's gender.</summary>
    public Gender? Gender { get; init; }

    /// <summary>UNIX timestamp in milliseconds of user's birthday.</summary>
    public long? Birthday { get; init; }

    /// <summary>UNIX timestamp in milliseconds of user registration.</summary>
    public long? RegisteredAt { get; init; }

    /// <summary>User's physical address details.</summary>
    public Address? Address { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for identify event.</summary>
public sealed record UserIdentifiedPayload
{
    /// <summary>The known database ID of the user.</summary>
    public required string UserId { get; init; }

    /// <summary>User profile attributes.</summary>
    public required UserTraits Traits { get; init; }
}

/// <summary>Payload for screen event.</summary>
public sealed record ScreenPayload
{
    /// <summary>The page title.</summary>
    public required string Title { get; init; }

    /// <summary>Full URL of the page.</summary>
    public required string Url { get; init; }

    /// <summary>URL pathname.</summary>
    public string? Pathname { get; init; }

    /// <summary>Previous page URL.</summary>
    public string? Referrer { get; init; }

    /// <summary>Query string parameters.</summary>
    public string? Search { get; init; }

    /// <summary>Extracted SEO keywords.</summary>
    public IReadOnlyList<string>? Keywords { get; init; }

    /// <summary>Parsed UTM campaign parameters.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for app state change events.</summary>
public sealed record AppStateChangedPayload
{
    /// <summary>The new application state.</summary>
    public required AppState NewState { get; init; }

    /// <summary>The previous application state.</summary>
    public AppState? PreviousState { get; init; }
}

/// <summary>Payload for click event.</summary>
public sealed record ClickedPayload
{
    /// <summary>The unique identifier of the clicked element (e.g., "submit_checkout_button").</summary>
    public required string ElementId { get; init; }

    /// <summary>The type of element clicked (e.g., "button", "link", "icon").</summary>
    public string? ElementType { get; init; }

    /// <summary>The visible text or title of the element, if applicable.</summary>
    public string? ElementTitle { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for view event.</summary>
public sealed record ViewedPayload
{
    /// <summary>The unique identifier of the viewed element (e.g., "services_section").</summary>
    public required string ElementId { get; init; }

    /// <summary>The type of element viewed.</summary>
    public string? ElementType { get; init; }

    /// <summary>The title of the element, if applicable.</summary>
    public string? ElementTitle { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}
