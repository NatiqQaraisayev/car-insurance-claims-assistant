namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     The business rules for a change of status.
///     They are checked in C#, so no prompt and no text in a claim can switch them off.
/// </summary>
public static class ClaimRules
{
    // Only allowed moves. Rejected and Paid are final, so they allow none.
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> _allowedMoves = new()
    {
        [ClaimStatus.Reported] = [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview] = [ClaimStatus.Approved, ClaimStatus.Rejected],
        [ClaimStatus.Approved] = [ClaimStatus.Paid],
        [ClaimStatus.Rejected] = [],
        [ClaimStatus.Paid] = [],
    };

    /// <summary>
    ///     Returns null when the change is allowed. Otherwise, one sentence that says why not.
    /// </summary>
    public static string? CheckChange(
        Claim claim,
        Policy policy,
        ClaimStatus newStatus,
        decimal? approvedAmount,
        string? reason)
    {
        var allowed = _allowedMoves[claim.Status];

        if (!allowed.Contains(newStatus))
        {
            return allowed.Length == 0
                ? $"Claim {claim.ClaimId} is {claim.Status}, which is final: its status cannot change."
                : $"Claim {claim.ClaimId} is {claim.Status}, so it cannot become {newStatus}. " +
                  $"It can only become {string.Join(" or ", allowed)}.";
        }

        if (newStatus == ClaimStatus.Approved)
        {
            if (approvedAmount is not > 0)
            {
                return $"To approve claim {claim.ClaimId}, the adjuster must give an amount in euros greater than 0.";
            }

            if (approvedAmount > policy.CoverLimit)
            {
                return $"The amount of {approvedAmount} euros is more than the cover limit of policy " +
                       $"{policy.PolicyNumber}, which is {policy.CoverLimit} euros.";
            }

            if (claim.AccidentDate < policy.StartDate || claim.AccidentDate > policy.EndDate)
            {
                return $"The accident on {claim.AccidentDate:yyyy-MM-dd} is outside the period of policy " +
                       $"{policy.PolicyNumber}, which runs from {policy.StartDate:yyyy-MM-dd} to {policy.EndDate:yyyy-MM-dd}.";
            }
        }

        if (newStatus == ClaimStatus.Rejected && string.IsNullOrWhiteSpace(reason))
        {
            return $"To reject claim {claim.ClaimId}, the adjuster must give a reason.";
        }

        return null;
    }
}
