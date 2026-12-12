using System;
using Tapsi.Ripple.Adapters;

namespace Tapsi.Ripple.Events;

/// <summary>Typed methods for every predefined Ripple event. All events are sent with the predefined schema version.</summary>
public sealed class EventsNamespace
{
    private readonly RippleClient _client;
    private readonly ILoggerAdapter _logger;

    internal EventsNamespace(RippleClient client, ILoggerAdapter logger)
    {
        _client = client;
        _logger = logger;
    }

    /// <summary>Tracks <c>app_state_changed</c>. The <c>foreground</c> and <c>background</c> states are deprecated and log a warning.</summary>
    /// <param name="payload">The event payload.</param>
    public void AppStateChanged(AppStateChangedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (payload.NewState is AppState.Background or AppState.Foreground)
        {
            var state = payload.NewState == AppState.Background ? "background" : "foreground";
            _logger.Warn($"AppState \"{state}\" is deprecated. Use \"opened\" or \"closed\" instead.");
        }

        _client.TrackPredefined(PredefinedEvents.AppStateChanged, payload);
    }

    /// <summary>Tracks <c>product_clicked</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductClicked(ProductClickedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductClicked, payload);
    }

    /// <summary>Tracks <c>product_viewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductViewed(ProductViewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductViewed, payload);
    }

    /// <summary>Tracks <c>product_shared</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductShared(ProductSharedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductShared, payload);
    }

    /// <summary>Tracks <c>products_searched</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductsSearched(ProductsSearchedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductsSearched, payload);
    }

    /// <summary>Tracks <c>product_list_viewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductListViewed(ProductListViewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductListViewed, payload);
    }

    /// <summary>Tracks <c>product_list_filtered</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductListFiltered(ProductListFilteredPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductListFiltered, payload);
    }

    /// <summary>Tracks <c>product_reviewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductReviewed(ProductReviewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductReviewed, payload);
    }

    /// <summary>Tracks <c>product_added_to_wishlist</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductAddedToWishlist(ProductWishlistPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductAddedToWishlist, payload);
    }

    /// <summary>Tracks <c>product_removed_from_wishlist</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductRemovedFromWishlist(ProductWishlistPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductRemovedFromWishlist, payload);
    }

    /// <summary>Tracks <c>product_added_to_cart</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductAddedToCart(CartModificationPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductAddedToCart, payload);
    }

    /// <summary>Tracks <c>product_removed_from_cart</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ProductRemovedFromCart(CartModificationPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ProductRemovedFromCart, payload);
    }

    /// <summary>Tracks <c>cart_viewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CartViewed(CartViewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CartViewed, payload);
    }

    /// <summary>Tracks <c>cart_emptied</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CartEmptied(CartEmptiedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CartEmptied, payload);
    }

    /// <summary>Tracks <c>checkout_started</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CheckoutStarted(CheckoutStartedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CheckoutStarted, payload);
    }

    /// <summary>Tracks <c>checkout_step_viewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CheckoutStepViewed(CheckoutStepPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CheckoutStepViewed, payload);
    }

    /// <summary>Tracks <c>checkout_step_completed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CheckoutStepCompleted(CheckoutStepPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CheckoutStepCompleted, payload);
    }

    /// <summary>Tracks <c>order_completed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderCompleted(OrderCompletedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderCompleted, payload);
    }

    /// <summary>Tracks <c>order_failed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderFailed(OrderFailedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderFailed, payload);
    }

    /// <summary>Tracks <c>order_cancelled</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderCancelled(OrderCancelledPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderCancelled, payload);
    }

    /// <summary>Tracks <c>order_shipped</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderShipped(OrderShippedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderShipped, payload);
    }

    /// <summary>Tracks <c>order_refunded</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderRefunded(OrderRefundedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderRefunded, payload);
    }

    /// <summary>Tracks <c>order_updated</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderUpdated(OrderUpdatedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderUpdated, payload);
    }

    /// <summary>Tracks <c>order_product_fulfilled</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderProductFulfilled(OrderProductFulfilledPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderProductFulfilled, payload);
    }

    /// <summary>Tracks <c>order_product_returned</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderProductReturned(OrderProductReturnedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderProductReturned, payload);
    }

    /// <summary>Tracks <c>order_fulfillment_status_updated</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderFulfillmentStatusUpdated(OrderFulfillmentStatusUpdatedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderFulfillmentStatusUpdated, payload);
    }

    /// <summary>Tracks <c>order_reviewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void OrderReviewed(OrderReviewedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.OrderReviewed, payload);
    }

    /// <summary>Tracks <c>coupon_entered</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CouponEntered(CouponEnteredRemovedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CouponEntered, payload);
    }

    /// <summary>Tracks <c>coupon_removed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CouponRemoved(CouponEnteredRemovedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CouponRemoved, payload);
    }

    /// <summary>Tracks <c>coupon_denied</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void CouponDenied(CouponDeniedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.CouponDenied, payload);
    }

    /// <summary>Tracks <c>promotion_viewed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PromotionViewed(PromotionPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PromotionViewed, payload);
    }

    /// <summary>Tracks <c>promotion_clicked</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PromotionClicked(PromotionPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PromotionClicked, payload);
    }

    /// <summary>Tracks <c>payment_authorized</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PaymentAuthorized(PaymentAuthorizedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PaymentAuthorized, payload);
    }

    /// <summary>Tracks <c>payment_captured</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PaymentCaptured(PaymentCapturedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PaymentCaptured, payload);
    }

    /// <summary>Tracks <c>payment_failed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PaymentFailed(PaymentFailedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PaymentFailed, payload);
    }

    /// <summary>Tracks <c>payment_refunded</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void PaymentRefunded(PaymentRefundedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.PaymentRefunded, payload);
    }

    /// <summary>Tracks <c>referral_shared</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ReferralShared(ReferralSharedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ReferralShared, payload);
    }

    /// <summary>Tracks <c>referral_applied</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ReferralApplied(ReferralAppliedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ReferralApplied, payload);
    }

    /// <summary>Tracks <c>incentive_granted</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void IncentiveGranted(IncentiveGrantedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.IncentiveGranted, payload);
    }

    /// <summary>Tracks <c>incentive_redeemed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void IncentiveRedeemed(IncentiveRedeemedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.IncentiveRedeemed, payload);
    }

    /// <summary>Tracks <c>incentive_claimed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void IncentiveClaimed(IncentiveClaimedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.IncentiveClaimed, payload);
    }

    /// <summary>Tracks <c>incentive_expired</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void IncentiveExpired(IncentiveExpiredPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.IncentiveExpired, payload);
    }

    /// <summary>Tracks <c>challenge_started</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ChallengeStarted(ChallengeStartedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ChallengeStarted, payload);
    }

    /// <summary>Tracks <c>challenge_completed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ChallengeCompleted(ChallengeCompletedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ChallengeCompleted, payload);
    }

    /// <summary>Tracks <c>challenge_step_completed</c>.</summary>
    /// <param name="payload">The event payload.</param>
    public void ChallengeStepCompleted(ChallengeStepCompletedPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        _client.TrackPredefined(PredefinedEvents.ChallengeStepCompleted, payload);
    }
}
