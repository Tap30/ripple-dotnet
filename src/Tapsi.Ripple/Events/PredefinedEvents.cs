using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Tapsi.Ripple.Events;

/// <summary>Names of the predefined Ripple events and the schema version they are sent with.</summary>
public static class PredefinedEvents
{
    /// <summary>The schema version attached to every predefined event.</summary>
    public const string SchemaVersion = "1";

    /// <summary>The <c>user_identified</c> event name.</summary>
    public const string UserIdentified = "user_identified";

    /// <summary>The <c>screened</c> event name.</summary>
    public const string Screened = "screened";

    /// <summary>The <c>app_state_changed</c> event name.</summary>
    public const string AppStateChanged = "app_state_changed";

    /// <summary>The <c>clicked</c> event name.</summary>
    public const string Clicked = "clicked";

    /// <summary>The <c>viewed</c> event name.</summary>
    public const string Viewed = "viewed";

    /// <summary>The <c>product_clicked</c> event name.</summary>
    public const string ProductClicked = "product_clicked";

    /// <summary>The <c>product_viewed</c> event name.</summary>
    public const string ProductViewed = "product_viewed";

    /// <summary>The <c>product_shared</c> event name.</summary>
    public const string ProductShared = "product_shared";

    /// <summary>The <c>products_searched</c> event name.</summary>
    public const string ProductsSearched = "products_searched";

    /// <summary>The <c>product_list_viewed</c> event name.</summary>
    public const string ProductListViewed = "product_list_viewed";

    /// <summary>The <c>product_list_filtered</c> event name.</summary>
    public const string ProductListFiltered = "product_list_filtered";

    /// <summary>The <c>product_reviewed</c> event name.</summary>
    public const string ProductReviewed = "product_reviewed";

    /// <summary>The <c>product_added_to_wishlist</c> event name.</summary>
    public const string ProductAddedToWishlist = "product_added_to_wishlist";

    /// <summary>The <c>product_removed_from_wishlist</c> event name.</summary>
    public const string ProductRemovedFromWishlist = "product_removed_from_wishlist";

    /// <summary>The <c>product_added_to_cart</c> event name.</summary>
    public const string ProductAddedToCart = "product_added_to_cart";

    /// <summary>The <c>product_removed_from_cart</c> event name.</summary>
    public const string ProductRemovedFromCart = "product_removed_from_cart";

    /// <summary>The <c>cart_viewed</c> event name.</summary>
    public const string CartViewed = "cart_viewed";

    /// <summary>The <c>cart_emptied</c> event name.</summary>
    public const string CartEmptied = "cart_emptied";

    /// <summary>The <c>checkout_started</c> event name.</summary>
    public const string CheckoutStarted = "checkout_started";

    /// <summary>The <c>checkout_step_viewed</c> event name.</summary>
    public const string CheckoutStepViewed = "checkout_step_viewed";

    /// <summary>The <c>checkout_step_completed</c> event name.</summary>
    public const string CheckoutStepCompleted = "checkout_step_completed";

    /// <summary>The <c>order_completed</c> event name.</summary>
    public const string OrderCompleted = "order_completed";

    /// <summary>The <c>order_failed</c> event name.</summary>
    public const string OrderFailed = "order_failed";

    /// <summary>The <c>order_cancelled</c> event name.</summary>
    public const string OrderCancelled = "order_cancelled";

    /// <summary>The <c>order_shipped</c> event name.</summary>
    public const string OrderShipped = "order_shipped";

    /// <summary>The <c>order_refunded</c> event name.</summary>
    public const string OrderRefunded = "order_refunded";

    /// <summary>The <c>order_updated</c> event name.</summary>
    public const string OrderUpdated = "order_updated";

    /// <summary>The <c>order_product_fulfilled</c> event name.</summary>
    public const string OrderProductFulfilled = "order_product_fulfilled";

    /// <summary>The <c>order_product_returned</c> event name.</summary>
    public const string OrderProductReturned = "order_product_returned";

    /// <summary>The <c>order_fulfillment_status_updated</c> event name.</summary>
    public const string OrderFulfillmentStatusUpdated = "order_fulfillment_status_updated";

    /// <summary>The <c>order_reviewed</c> event name.</summary>
    public const string OrderReviewed = "order_reviewed";

    /// <summary>The <c>coupon_entered</c> event name.</summary>
    public const string CouponEntered = "coupon_entered";

    /// <summary>The <c>coupon_removed</c> event name.</summary>
    public const string CouponRemoved = "coupon_removed";

    /// <summary>The <c>coupon_denied</c> event name.</summary>
    public const string CouponDenied = "coupon_denied";

    /// <summary>The <c>promotion_viewed</c> event name.</summary>
    public const string PromotionViewed = "promotion_viewed";

    /// <summary>The <c>promotion_clicked</c> event name.</summary>
    public const string PromotionClicked = "promotion_clicked";

    /// <summary>The <c>payment_authorized</c> event name.</summary>
    public const string PaymentAuthorized = "payment_authorized";

    /// <summary>The <c>payment_captured</c> event name.</summary>
    public const string PaymentCaptured = "payment_captured";

    /// <summary>The <c>payment_failed</c> event name.</summary>
    public const string PaymentFailed = "payment_failed";

    /// <summary>The <c>payment_refunded</c> event name.</summary>
    public const string PaymentRefunded = "payment_refunded";

    /// <summary>The <c>referral_shared</c> event name.</summary>
    public const string ReferralShared = "referral_shared";

    /// <summary>The <c>referral_applied</c> event name.</summary>
    public const string ReferralApplied = "referral_applied";

    /// <summary>The <c>incentive_granted</c> event name.</summary>
    public const string IncentiveGranted = "incentive_granted";

    /// <summary>The <c>incentive_redeemed</c> event name.</summary>
    public const string IncentiveRedeemed = "incentive_redeemed";

    /// <summary>The <c>incentive_claimed</c> event name.</summary>
    public const string IncentiveClaimed = "incentive_claimed";

    /// <summary>The <c>incentive_expired</c> event name.</summary>
    public const string IncentiveExpired = "incentive_expired";

    /// <summary>The <c>challenge_started</c> event name.</summary>
    public const string ChallengeStarted = "challenge_started";

    /// <summary>The <c>challenge_completed</c> event name.</summary>
    public const string ChallengeCompleted = "challenge_completed";

    /// <summary>The <c>challenge_step_completed</c> event name.</summary>
    public const string ChallengeStepCompleted = "challenge_step_completed";

    private static readonly FrozenSet<string> _names = new[]
    {
        UserIdentified,
        Screened,
        AppStateChanged,
        Clicked,
        Viewed,
        ProductClicked,
        ProductViewed,
        ProductShared,
        ProductsSearched,
        ProductListViewed,
        ProductListFiltered,
        ProductReviewed,
        ProductAddedToWishlist,
        ProductRemovedFromWishlist,
        ProductAddedToCart,
        ProductRemovedFromCart,
        CartViewed,
        CartEmptied,
        CheckoutStarted,
        CheckoutStepViewed,
        CheckoutStepCompleted,
        OrderCompleted,
        OrderFailed,
        OrderCancelled,
        OrderShipped,
        OrderRefunded,
        OrderUpdated,
        OrderProductFulfilled,
        OrderProductReturned,
        OrderFulfillmentStatusUpdated,
        OrderReviewed,
        CouponEntered,
        CouponRemoved,
        CouponDenied,
        PromotionViewed,
        PromotionClicked,
        PaymentAuthorized,
        PaymentCaptured,
        PaymentFailed,
        PaymentRefunded,
        ReferralShared,
        ReferralApplied,
        IncentiveGranted,
        IncentiveRedeemed,
        IncentiveClaimed,
        IncentiveExpired,
        ChallengeStarted,
        ChallengeCompleted,
        ChallengeStepCompleted,
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Gets every predefined event name.</summary>
    public static IReadOnlyCollection<string> All => _names;

    /// <summary>Returns whether <paramref name="name"/> is exactly a predefined event name.</summary>
    /// <param name="name">The event name to test.</param>
    /// <returns><see langword="true"/> for a predefined event name.</returns>
    public static bool IsPredefined(string? name) => name is not null && _names.Contains(name);
}
