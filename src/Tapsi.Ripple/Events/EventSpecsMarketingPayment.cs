using System.Collections.Generic;

namespace Tapsi.Ripple.Events;

/// <summary>Payload for coupon entered/removed events.</summary>
public sealed record CouponEnteredRemovedPayload
{
    /// <summary>The coupon being entered or removed.</summary>
    public required Coupon Coupon { get; init; }

    /// <summary>The checkout session context.</summary>
    public required Checkout Checkout { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for coupon denied event.</summary>
public sealed record CouponDeniedPayload
{
    /// <summary>The coupon that was rejected.</summary>
    public required Coupon Coupon { get; init; }

    /// <summary>The checkout session context.</summary>
    public required Checkout Checkout { get; init; }

    /// <summary>Reason the coupon was denied.</summary>
    public required string Reason { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for promotion events (viewed/clicked).</summary>
public sealed record PromotionPayload
{
    /// <summary>Unique identifier for the promotion/banner.</summary>
    public required string PromotionId { get; init; }

    /// <summary>Human-readable title of the promotion.</summary>
    public string? PromotionTitle { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for payment authorized event.</summary>
public sealed record PaymentAuthorizedPayload
{
    /// <summary>The payment authorization details.</summary>
    public required Payment Payment { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for payment captured event.</summary>
public sealed record PaymentCapturedPayload
{
    /// <summary>The payment capture details.</summary>
    public required Payment Payment { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for payment failed event.</summary>
public sealed record PaymentFailedPayload
{
    /// <summary>The failed payment details.</summary>
    public required Payment Payment { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for payment refunded event.</summary>
public sealed record PaymentRefundedPayload
{
    /// <summary>The refunded payment details.</summary>
    public required Payment Payment { get; init; }

    /// <summary>Reason for the refund.</summary>
    public string? Reason { get; init; }

    /// <summary>The amount returned in this specific transaction.</summary>
    public required Money ReturnedAmount { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for referral shared event.</summary>
public sealed record ReferralSharedPayload
{
    /// <summary>The referral object that was shared.</summary>
    public required Referral Referral { get; init; }

    /// <summary>The medium through which it was shared (e.g., "whatsapp", "email").</summary>
    public string? Medium { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for referral applied event.</summary>
public sealed record ReferralAppliedPayload
{
    /// <summary>The referral object that was applied.</summary>
    public required Referral Referral { get; init; }

    /// <summary>The UI flow or surface where the referral was applied (e.g., "checkout", "registration").</summary>
    public string? Flow { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for incentive granted event.</summary>
public sealed record IncentiveGrantedPayload
{
    /// <summary>The incentive that was granted.</summary>
    public required Incentive Incentive { get; init; }

    /// <summary>Identifier for the source triggering the grant (e.g., Order ID).</summary>
    public string? SourceId { get; init; }

    /// <summary>Descriptive title of the source.</summary>
    public string? SourceTitle { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for incentive redeemed event.</summary>
public sealed record IncentiveRedeemedPayload
{
    /// <summary>The incentive being redeemed.</summary>
    public required Incentive Incentive { get; init; }

    /// <summary>Identifier for what consumed the incentive (e.g., Order ID).</summary>
    public string? RedeemerId { get; init; }

    /// <summary>Descriptive title of the redeemer.</summary>
    public string? RedeemerTitle { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for incentive claimed event.</summary>
public sealed record IncentiveClaimedPayload
{
    /// <summary>The incentive that was claimed.</summary>
    public required Incentive Incentive { get; init; }

    /// <summary>Identifier for the origin of the claimable reward.</summary>
    public string? SourceId { get; init; }

    /// <summary>Descriptive title of the source.</summary>
    public string? SourceTitle { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for incentive expired event.</summary>
public sealed record IncentiveExpiredPayload
{
    /// <summary>The incentive that expired.</summary>
    public required Incentive Incentive { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for gamification challenge started event.</summary>
public sealed record ChallengeStartedPayload
{
    /// <summary>The challenge that was started.</summary>
    public required Challenge Challenge { get; init; }

    /// <summary>Gets the campaign value.</summary>
    public Campaign? Campaign { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for gamification challenge completed event.</summary>
public sealed record ChallengeCompletedPayload
{
    /// <summary>The challenge that was completed.</summary>
    public required Challenge Challenge { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}

/// <summary>Payload for gamification challenge step completed event.</summary>
public sealed record ChallengeStepCompletedPayload
{
    /// <summary>The challenge containing the step.</summary>
    public required Challenge Challenge { get; init; }

    /// <summary>The identifier or index of the step completed.</summary>
    public required string Step { get; init; }

    /// <summary>Custom additional properties.</summary>
    public IReadOnlyDictionary<string, object>? CustomProperties { get; init; }
}
