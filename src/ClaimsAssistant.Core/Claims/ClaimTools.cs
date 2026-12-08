using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     The tools that the model may ask for. Each public method is one tool.
///     A tool never throws for a normal problem: it returns an error that the model can read.
/// </summary>
/// <param name="confirm">
///     Asked before every change, with a sentence that describes it. Return false to stop the change.
///     null means no one is asked.
/// </param>
public sealed class ClaimTools(ClaimsStore store, Func<string, bool>? confirm = null)
{
    [Description("Gets one car-insurance policy by its policy number, for example NG-20431. " +
                 "Returns the policyholder, the car, the cover type, the excess, the cover limit and the policy period. " +
                 "ThirdParty cover pays only for damage to other people and their property; Comprehensive also pays for the policyholder's own car. " +
                 "Use it to answer questions about a policy, or to check a claim against its policy.")]
    public object GetPolicy([Description("The policy number, for example NG-20431.")] string policyNumber)
    {
        return store.FindPolicy(policyNumber) is { } policy
            ? policy
            : Error($"There is no policy with the number '{policyNumber}'.");
    }

    [Description("")]
    public object GetClaim([Description("The claim ID, for example C-1001.")] string claimId)
    {
        // ToDo: implement
        throw new NotImplementedException();
    }

    [Description("Changes the status of one claim. Use it only when the adjuster asks for this change in the current conversation. " +
                 "The allowed changes are: Reported to UnderReview; UnderReview to Approved or Rejected; Approved to Paid. " +
                 "Approved needs approvedAmount in euros. Rejected needs the reason that the adjuster gave. " +
                 "If the change is not allowed, the result says why: tell the adjuster, and do not try another status.")]
    public object UpdateClaimStatus(
        [Description("The claim ID, for example C-1001.")] string claimId,
        [Description("The new status.")] ClaimStatus newStatus,
        [Description("Only for Approved: the amount to pay, in euros.")] decimal? approvedAmount = null,
        [Description("Only for Rejected: the reason that the adjuster gave. Never invent one.")] string? reason = null)
    {
        // ToDo: Implement
        throw new NotImplementedException();
    }

    /// <summary>
    ///     The three methods as tools for ChatOptions.Tools.
    /// </summary>
    public IList<AITool> AsTools() =>
    [
        AIFunctionFactory.Create(GetPolicy),
        AIFunctionFactory.Create(GetClaim),
        AIFunctionFactory.Create(UpdateClaimStatus),
    ];

    private static object Error(string message) => new { error = message };
}
