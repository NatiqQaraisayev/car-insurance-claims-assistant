namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     The business rules for a change of status. so no prompt and no
///     text in a claim can switch them off.
/// </summary>
public static class ClaimRules
{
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
        // ToDo: Implement the business rules for checking claim status changes
        return null;
    }
}
