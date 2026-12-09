using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Tapsi.Ripple.Events;
using Tapsi.Ripple.Json;
using Tapsi.Ripple.Tests.Fakes;
using Xunit;

namespace Tapsi.Ripple.Tests;

public class EventSpecsTests
{
    /// <summary>The 49 predefined names, copied from <c>PREDEFINED_EVENT_NAMES</c> in <c>ripple-ts/internals/core/event-specs.ts</c>.</summary>
    private static readonly string[] _predefinedNames =
    [
        "user_identified", "screened", "app_state_changed", "clicked", "viewed",
        "product_clicked", "product_viewed", "product_shared", "products_searched", "product_list_viewed",
        "product_list_filtered", "product_reviewed", "product_added_to_wishlist", "product_removed_from_wishlist",
        "product_added_to_cart", "product_removed_from_cart", "cart_viewed", "cart_emptied",
        "checkout_started", "checkout_step_viewed", "checkout_step_completed",
        "order_completed", "order_failed", "order_cancelled", "order_shipped", "order_refunded", "order_updated",
        "order_product_fulfilled", "order_product_returned", "order_fulfillment_status_updated", "order_reviewed",
        "coupon_entered", "coupon_removed", "coupon_denied", "promotion_viewed", "promotion_clicked",
        "payment_authorized", "payment_captured", "payment_failed", "payment_refunded",
        "referral_shared", "referral_applied",
        "incentive_granted", "incentive_redeemed", "incentive_claimed", "incentive_expired",
        "challenge_started", "challenge_completed", "challenge_step_completed",
    ];

    private static readonly Money _iri = new() { Amount = 10, Currency = "IRR" };

    private static JsonElement Payload(object value) => RippleJson.ToElement(value);

    [RefFact("event-specs", 1)]
    public void ReturnsTrueForAPredefinedEventName()
    {
        Assert.True(PredefinedEvents.IsPredefined("product_viewed"));
    }

    [RefFact("event-specs", 2)]
    public void ReturnsTrueForEveryPredefinedEventName()
    {
        Assert.Equal(49, _predefinedNames.Length);
        Assert.All(_predefinedNames, name => Assert.True(PredefinedEvents.IsPredefined(name), name));
        Assert.Equal(_predefinedNames.OrderBy(n => n, System.StringComparer.Ordinal), PredefinedEvents.All.OrderBy(n => n, System.StringComparer.Ordinal));
    }

    [RefFact("event-specs", 3)]
    public void ReturnsFalseForACustomEventName()
    {
        Assert.False(PredefinedEvents.IsPredefined("custom.event"));
    }

    [RefFact("event-specs", 4)]
    public void ReturnsFalseForAnEmptyEventName()
    {
        Assert.False(PredefinedEvents.IsPredefined(string.Empty));
        Assert.False(PredefinedEvents.IsPredefined(null));
    }

    [RefFact("event-specs", 5)]
    public void ReturnsFalseForANameThatIsAPrefixOfAPredefinedEvent()
    {
        Assert.False(PredefinedEvents.IsPredefined("product"));
    }

    [RefFact("kt-event-specs", 1)]
    public void RecognizesExactPredefinedNamesOnly()
    {
        Assert.True(PredefinedEvents.IsPredefined("product_viewed"));
        Assert.False(PredefinedEvents.IsPredefined("product"));
        Assert.False(PredefinedEvents.IsPredefined("custom.event"));
        Assert.True(PredefinedEvents.IsPredefined("order_reviewed"));
        Assert.False(PredefinedEvents.IsPredefined("coupon_redeemed"));
        Assert.False(PredefinedEvents.IsPredefined("Product_Viewed"));
    }

    [RefFact("kt-event-specs", 2)]
    public void CheckoutOrderExcludesIdentifiersFromItsSerializedPayload()
    {
        var checkout = new Checkout { Step = "payment", Order = new CheckoutOrder { Products = [], TotalValue = _iri } };

        var order = Payload(checkout).GetProperty("order");

        Assert.False(order.TryGetProperty("orderId", out _));
        Assert.False(order.TryGetProperty("transactionId", out _));
        Assert.False(order.TryGetProperty("checkoutId", out _));
        Assert.True(order.TryGetProperty("totalValue", out _));
    }

    [RefFact("kt-event-specs", 4)]
    public void PredefinedEventEncodesPayloadAsJsonObjectAndOmitsNulls()
    {
        var payload = Payload(new ScreenPayload
        {
            Title = "Home",
            Url = "https://example.test/home",
            Keywords = ["food", "delivery"],
            Campaign = new Campaign { Source = "app", Medium = "push" },
        });

        Assert.Equal(JsonValueKind.Object, payload.ValueKind);
        Assert.Equal("Home", payload.GetProperty("title").GetString());
        Assert.Equal("https://example.test/home", payload.GetProperty("url").GetString());
        Assert.Equal("app", payload.GetProperty("campaign").GetProperty("source").GetString());
        Assert.False(payload.GetProperty("campaign").TryGetProperty("name", out _));
        Assert.False(payload.TryGetProperty("pathname", out _));
        Assert.Equal(["food", "delivery"], payload.GetProperty("keywords").EnumerateArray().Select(k => k.GetString()));
    }

    [RefFact("kt-event-specs", 5)]
    public void PredefinedEventPreservesNestedMoneyCategoryAndCustomProperties()
    {
        var product = new Product
        {
            ProductId = "p1",
            ProductTitle = "Coffee",
            Price = new Money { Amount = 12_500m, Currency = "IRR" },
            Category = new Category { Id = "c1", Title = "Drinks" },
            CustomProperties = new Dictionary<string, object> { ["source"] = "test" },
        };

        var json = Payload(new ProductClickedPayload { Product = product }).GetProperty("product");

        Assert.Equal("p1", json.GetProperty("productId").GetString());
        Assert.Equal(12_500m, json.GetProperty("price").GetProperty("amount").GetDecimal());
        Assert.Equal("IRR", json.GetProperty("price").GetProperty("currency").GetString());
        Assert.Equal("Drinks", json.GetProperty("category").GetProperty("title").GetString());
        Assert.Equal("test", json.GetProperty("customProperties").GetProperty("source").GetString());
    }

    [RefFact("kt-event-specs", 6)]
    public void AppStateSerializesWithItsDeclaredName()
    {
        var payload = Payload(new AppStateChangedPayload { NewState = AppState.Foreground, PreviousState = AppState.Background });

        Assert.Equal("foreground", payload.GetProperty("newState").GetString());
        Assert.Equal("background", payload.GetProperty("previousState").GetString());
    }

    [RefFact("kt-event-specs", 9)]
    public void IdentifiedUserPayloadIncludesTraitsAndCustomProperties()
    {
        var payload = Payload(new UserIdentifiedPayload
        {
            UserId = "u1",
            Traits = new UserTraits
            {
                Email = "u@example.test",
                CustomProperties = new Dictionary<string, object> { ["tier"] = "gold" },
            },
        });

        Assert.Equal("u1", payload.GetProperty("userId").GetString());
        Assert.Equal("u@example.test", payload.GetProperty("traits").GetProperty("email").GetString());
        Assert.Equal("gold", payload.GetProperty("traits").GetProperty("customProperties").GetProperty("tier").GetString());
    }

    [RefFact("kt-event-specs", 10)]
    public void CartEventsEncodeCartObjectAndCustomProperties()
    {
        var product = new Product { ProductId = "p1", Price = new Money { Amount = 10, Currency = "IRR" } };
        var cart = new Cart
        {
            CartId = "cart-1",
            Products = [product],
            CustomProperties = new Dictionary<string, object> { ["channel"] = "mobile" },
        };

        var modification = Payload(new CartModificationPayload
        {
            Product = product,
            Cart = cart,
            CustomProperties = new Dictionary<string, object> { ["source"] = "button" },
        });
        var viewed = Payload(new CartViewedPayload { Cart = cart });

        Assert.Equal("cart-1", modification.GetProperty("cart").GetProperty("cartId").GetString());
        Assert.Equal("p1", modification.GetProperty("cart").GetProperty("products")[0].GetProperty("productId").GetString());
        Assert.Equal("mobile", modification.GetProperty("cart").GetProperty("customProperties").GetProperty("channel").GetString());
        Assert.Equal("button", modification.GetProperty("customProperties").GetProperty("source").GetString());
        Assert.Equal("cart-1", viewed.GetProperty("cart").GetProperty("cartId").GetString());
        Assert.False(modification.TryGetProperty("cartId", out _));
        Assert.False(viewed.TryGetProperty("products", out _));
    }

    [RefFact("kt-event-specs", 11)]
    public void AddressAndCouponPreserveCustomProperties()
    {
        var address = new Address
        {
            FullAddress = "Main St",
            City = "Tehran",
            CustomProperties = new Dictionary<string, object> { ["zone"] = "north" },
        };
        var coupon = new Coupon
        {
            Code = "SAVE",
            Amount = new Money { Amount = 1000, Currency = "IRR" },
            CustomProperties = new Dictionary<string, object> { ["campaign"] = "summer" },
        };

        var shipping = Payload(new Shipping { Price = new Money { Amount = 500, Currency = "IRR" }, Method = "standard", Destination = address });
        var couponPayload = Payload(new CouponEnteredRemovedPayload
        {
            Coupon = coupon,
            Checkout = new Checkout { Order = new CheckoutOrder { Products = [], TotalValue = _iri }, Step = "1" },
        });

        Assert.Equal("north", shipping.GetProperty("destination").GetProperty("customProperties").GetProperty("zone").GetString());
        Assert.Equal("summer", couponPayload.GetProperty("coupon").GetProperty("customProperties").GetProperty("campaign").GetString());
    }

    [Fact]
    public void LocationsAndEnumsKeepTheirContractJsonNames()
    {
        var address = Payload(new Address
        {
            FullAddress = "x",
            City = "y",
            Location = new GeoLocation { Latitude = 35.7, Longitude = 51.4 },
        });
        var traits = Payload(new UserTraits { Gender = Gender.Female, Age = 30, Birthday = 631152000000 });
        var sort = Payload(new Sort { Key = "price", Value = SortDirection.Dsc });
        var arrival = Payload(new ShippingArrival { AbsoluteArriveAt = 1, RangeArriveAt = [1, 2] });

        Assert.Equal(35.7, address.GetProperty("location").GetProperty("lat").GetDouble());
        Assert.Equal(51.4, address.GetProperty("location").GetProperty("long").GetDouble());
        Assert.Equal("female", traits.GetProperty("gender").GetString());
        Assert.Equal(30, traits.GetProperty("age").GetInt32());
        Assert.Equal(631152000000, traits.GetProperty("birthday").GetInt64());
        Assert.Equal("dsc", sort.GetProperty("value").GetString());
        Assert.Equal(2, arrival.GetProperty("rangeArriveAt").GetArrayLength());
    }

    [RefFact("kt-json-payload", 1)]
    public async Task DictionaryPayloadConvertsPrimitiveAndNestedValuesToJson()
    {
        using var h = ClientHarness.Create();

        await h.Client.InitAsync(TestContext.Current.CancellationToken);
        h.Client.Track("mapped", new Dictionary<string, object?>
        {
            ["string"] = "value",
            ["int"] = 3,
            ["long"] = 4L,
            ["double"] = 2.5,
            ["boolean"] = true,
            ["map"] = new Dictionary<string, object?> { ["nested"] = "yes" },
            ["list"] = new object?[] { 1, "two", false },
            ["array"] = new[] { "a", "b" },
            ["json"] = JsonDocument.Parse("""{"kept":"as-is"}""").RootElement,
            ["none"] = null,
        });

        var payload = Assert.Single(await h.SavedEventsAsync()).Payload!.Value;

        Assert.Equal("value", payload.GetProperty("string").GetString());
        Assert.Equal(3, payload.GetProperty("int").GetInt32());
        Assert.Equal(4L, payload.GetProperty("long").GetInt64());
        Assert.Equal(2.5, payload.GetProperty("double").GetDouble());
        Assert.True(payload.GetProperty("boolean").GetBoolean());
        Assert.Equal("yes", payload.GetProperty("map").GetProperty("nested").GetString());
        Assert.Equal(3, payload.GetProperty("list").GetArrayLength());
        Assert.Equal("a", payload.GetProperty("array")[0].GetString());
        Assert.Equal("as-is", payload.GetProperty("json").GetProperty("kept").GetString());
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("none").ValueKind);
    }
}
