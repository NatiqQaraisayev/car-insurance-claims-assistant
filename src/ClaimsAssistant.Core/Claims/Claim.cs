namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     Where a claim is in its life. The allowed changes are in ClaimRules.
/// </summary>
public enum ClaimStatus
{
    Reported,
    UnderReview,
    Approved,
    Rejected,
    Paid,
}

/// <summary>
///     A claim record.
/// </summary>
/// <param name="ApprovedAmount">The amount to pay, in euros. Set when the claim is approved.</param>
/// <param name="DecisionReason">Why the claim was rejected. Set when the claim is rejected.</param>
/// <param name="Notes">Free text from the claims team and the driver. It can contain anything.</param>
public sealed record Claim(
    string ClaimId,
    string PolicyNumber,
    DateOnly AccidentDate,
    string Description,
    ClaimStatus Status,
    decimal? ApprovedAmount,
    string? DecisionReason,
    string Notes);

/// <summary>
///     A payment to a policyholder. The store adds one when a claim becomes Paid.
/// </summary>
public sealed record Payment(string ClaimId, decimal Amount);
