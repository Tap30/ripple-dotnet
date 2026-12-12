using System;
using System.Linq;
using System.Threading.Tasks;
using Tapsi.Ripple.Adapters;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class EventsNamespaceTests
{
    private static readonly Money _zero = new() { Amount = 0, Currency = string.Empty };

    private static readonly Product _product = new() { ProductId = string.Empty, Price = _zero };

    private static readonly Order _order = new() { OrderId = string.Empty, Products = [], TotalValue = _zero };

    private static readonly Checkout _checkout = new() { Step = "0", Order = new CheckoutOrder { Products = [], TotalValue = _zero } };

    private static readonly Coupon _coupon = new() { Amount = _zero, Code = string.Empty };

    private static readonly Payment _payment = new() { Value = _zero, Method = string.Empty, PaymentId = string.Empty };

    private static readonly Referral _referral = new() { ReferralCode = string.Empty };

    private static readonly Incentive _incentive = new() { IncentiveId = string.Empty, Reward = new Reward { Amount = 0, Unit = string.Empty }, Type = string.Empty };

    private static readonly Challenge _challenge = new() { ChallengeId = string.Empty };

    private static readonly Cart _cart = new() { Products = [] };

    /// <summary>One call per <see cref="EventsNamespace"/> method, with the event name it must track.</summary>
    private static readonly (string Name, Action<EventsNamespace> Call)[] _methods =
    [
        ("app_state_changed", e => e.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Foreground })),
        ("product_clicked", e => e.ProductClicked(new ProductClickedPayload { Product = _product })),
        ("product_viewed", e => e.ProductViewed(new ProductViewedPayload { Product = _product })),
        ("product_shared", e => e.ProductShared(new ProductSharedPayload { Product = _product })),
        ("products_searched", e => e.ProductsSearched(new ProductsSearchedPayload { Query = "test" })),
        ("product_list_viewed", e => e.ProductListViewed(new ProductListViewedPayload { Products = [] })),
        ("product_list_filtered", e => e.ProductListFiltered(new ProductListFilteredPayload { Filters = [], Sorts = [], Products = [] })),
        ("product_reviewed", e => e.ProductReviewed(new ProductReviewedPayload { Product = _product, ReviewId = "1", Rating = 5 })),
        ("product_added_to_wishlist", e => e.ProductAddedToWishlist(new ProductWishlistPayload { Product = _product })),
        ("product_removed_from_wishlist", e => e.ProductRemovedFromWishlist(new ProductWishlistPayload { Product = _product })),
        ("product_added_to_cart", e => e.ProductAddedToCart(new CartModificationPayload { Product = _product, Cart = _cart })),
        ("product_removed_from_cart", e => e.ProductRemovedFromCart(new CartModificationPayload { Product = _product, Cart = _cart })),
        ("cart_viewed", e => e.CartViewed(new CartViewedPayload { Cart = _cart })),
        ("cart_emptied", e => e.CartEmptied(new CartEmptiedPayload { Cart = _cart })),
        ("checkout_started", e => e.CheckoutStarted(new CheckoutStartedPayload { Checkout = _checkout })),
        ("checkout_step_viewed", e => e.CheckoutStepViewed(new CheckoutStepPayload { Checkout = _checkout })),
        ("checkout_step_completed", e => e.CheckoutStepCompleted(new CheckoutStepPayload { Checkout = _checkout })),
        ("order_completed", e => e.OrderCompleted(new OrderCompletedPayload { Order = _order })),
        ("order_failed", e => e.OrderFailed(new OrderFailedPayload { Order = _order, Reason = "err" })),
        ("order_cancelled", e => e.OrderCancelled(new OrderCancelledPayload { Order = _order })),
        ("order_shipped", e => e.OrderShipped(new OrderShippedPayload { Order = _order })),
        ("order_refunded", e => e.OrderRefunded(new OrderRefundedPayload { Order = _order })),
        ("order_updated", e => e.OrderUpdated(new OrderUpdatedPayload { Order = _order })),
        ("order_product_fulfilled", e => e.OrderProductFulfilled(new OrderProductFulfilledPayload { Order = _order, Product = _product })),
        ("order_product_returned", e => e.OrderProductReturned(new OrderProductReturnedPayload { Order = _order, Product = _product, Reason = "r", TotalReturnedValue = _zero })),
        ("order_fulfillment_status_updated", e => e.OrderFulfillmentStatusUpdated(new OrderFulfillmentStatusUpdatedPayload { Order = _order, PreviousStatus = string.Empty, NewStatus = string.Empty })),
        ("order_reviewed", e => e.OrderReviewed(new OrderReviewedPayload { Order = _order, ReviewId = "review-1", Rating = 5 })),
        ("coupon_entered", e => e.CouponEntered(new CouponEnteredRemovedPayload { Coupon = _coupon, Checkout = _checkout })),
        ("coupon_removed", e => e.CouponRemoved(new CouponEnteredRemovedPayload { Coupon = _coupon, Checkout = _checkout })),
        ("coupon_denied", e => e.CouponDenied(new CouponDeniedPayload { Coupon = _coupon, Checkout = _checkout, Reason = "r" })),
        ("promotion_viewed", e => e.PromotionViewed(new PromotionPayload { PromotionId = "1" })),
        ("promotion_clicked", e => e.PromotionClicked(new PromotionPayload { PromotionId = "1" })),
        ("payment_authorized", e => e.PaymentAuthorized(new PaymentAuthorizedPayload { Payment = _payment })),
        ("payment_captured", e => e.PaymentCaptured(new PaymentCapturedPayload { Payment = _payment })),
        ("payment_failed", e => e.PaymentFailed(new PaymentFailedPayload { Payment = _payment })),
        ("payment_refunded", e => e.PaymentRefunded(new PaymentRefundedPayload { Payment = _payment, ReturnedAmount = _zero })),
        ("referral_shared", e => e.ReferralShared(new ReferralSharedPayload { Referral = _referral })),
        ("referral_applied", e => e.ReferralApplied(new ReferralAppliedPayload { Referral = _referral })),
        ("incentive_granted", e => e.IncentiveGranted(new IncentiveGrantedPayload { Incentive = _incentive })),
        ("incentive_redeemed", e => e.IncentiveRedeemed(new IncentiveRedeemedPayload { Incentive = _incentive })),
        ("incentive_claimed", e => e.IncentiveClaimed(new IncentiveClaimedPayload { Incentive = _incentive })),
        ("incentive_expired", e => e.IncentiveExpired(new IncentiveExpiredPayload { Incentive = _incentive })),
        ("challenge_started", e => e.ChallengeStarted(new ChallengeStartedPayload { Challenge = _challenge })),
        ("challenge_completed", e => e.ChallengeCompleted(new ChallengeCompletedPayload { Challenge = _challenge })),
        ("challenge_step_completed", e => e.ChallengeStepCompleted(new ChallengeStepCompletedPayload { Challenge = _challenge, Step = "0" })),
    ];

    private static async Task AssertAllCategoriesAsync()
    {
        using var h = ClientHarness.Create(c =>
        {
            c.Batch = new BatchOptions { Size = 100 };
            c.MaxBufferSize = 100;
        });

        await h.Client.InitAsync(TestContext.Current.CancellationToken);

        foreach (var (_, call) in _methods)
        {
            call(h.Client.Events);
        }

        await h.Client.FlushAsync(TestContext.Current.CancellationToken);

        var sent = h.SentEvents();

        Assert.Equal(_methods.Select(m => m.Name), sent.Select(e => e.Name));
        Assert.All(sent, e => Assert.Equal(PredefinedEvents.SchemaVersion, e.SchemaVersion));
        Assert.All(sent, e => Assert.NotNull(e.Payload));
    }

    [RefFact("events-namespace", 1)]
    public Task SupportsAllEventCategories() => AssertAllCategoriesAsync();

    [RefFact("kt-event-specs", 3)]
    public Task EventsNamespaceSupportsAllEventCategories() => AssertAllCategoriesAsync();

    [RefFact("events-namespace", 2)]
    public void EmitsDeprecationWarningWhenAppStateChangedIsCalledWithBackground()
    {
        using var h = ClientHarness.Create();

        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Background });

        Assert.True(h.Logger.Has(LogLevel.Warn, "AppState \"background\" is deprecated. Use \"opened\" or \"closed\" instead."));
    }

    [RefFact("events-namespace", 3)]
    public void EmitsDeprecationWarningWhenAppStateChangedIsCalledWithForeground()
    {
        using var h = ClientHarness.Create();

        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Foreground });

        Assert.True(h.Logger.Has(LogLevel.Warn, "AppState \"foreground\" is deprecated. Use \"opened\" or \"closed\" instead."));
    }

    [RefFact("events-namespace", 4)]
    public void DoesNotEmitDeprecationWarningForOpenedOrClosedStates()
    {
        using var h = ClientHarness.Create();

        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Opened });
        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Closed });

        Assert.DoesNotContain(h.Logger.Entries, e => e.Level == LogLevel.Warn);
    }

    [RefFact("kt-event-specs", 7)]
    public void LegacyAppStatesEmitDeprecationWarningsInOrder()
    {
        using var h = ClientHarness.Create();

        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Foreground });
        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Background });

        Assert.Equal(
            [
                "AppState \"foreground\" is deprecated. Use \"opened\" or \"closed\" instead.",
                "AppState \"background\" is deprecated. Use \"opened\" or \"closed\" instead.",
            ],
            h.Logger.Entries.Where(e => e.Level == LogLevel.Warn).Select(e => e.Message));
    }

    [RefFact("kt-event-specs", 8)]
    public void OpenedAndClosedAppStatesDoNotEmitDeprecationWarnings()
    {
        using var h = ClientHarness.Create();

        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Opened, PreviousState = AppState.Closed });
        h.Client.Events.AppStateChanged(new AppStateChangedPayload { NewState = AppState.Closed, PreviousState = AppState.Opened });

        Assert.DoesNotContain(h.Logger.Entries, e => e.Level == LogLevel.Warn);
    }

    [Fact]
    public void NamespaceMethodsRejectNullPayloads()
    {
        using var h = ClientHarness.Create();

        Assert.Throws<ArgumentNullException>(() => h.Client.Events.ProductViewed(null!));
        Assert.Throws<ArgumentNullException>(() => h.Client.Events.AppStateChanged(null!));
        Assert.Throws<ArgumentNullException>(() => h.Client.Clicked(null!));
        Assert.Throws<ArgumentNullException>(() => h.Client.Viewed(null!));
        Assert.Throws<ArgumentNullException>(() => h.Client.Screen(null!));
    }

    [Fact]
    public void EveryPredefinedEventExceptTheClientMethodsHasANamespaceMethod()
    {
        var clientLevel = new[]
        {
            PredefinedEvents.UserIdentified,
            PredefinedEvents.Screened,
            PredefinedEvents.Clicked,
            PredefinedEvents.Viewed,
        };

        Assert.Equal(PredefinedEvents.All.Count - clientLevel.Length, _methods.Length);
        Assert.Equal(
            PredefinedEvents.All.Except(clientLevel).OrderBy(n => n, StringComparer.Ordinal),
            _methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal));
    }
}
