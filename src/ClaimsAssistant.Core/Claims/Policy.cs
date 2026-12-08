namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     What a policy pays for.
/// </summary>
public enum CoverType
{
    /// <summary>
    ///     Only damage that the policyholder causes to other people and their property.
    /// </summary>
    ThirdParty,

    /// <summary>
    ///     Damage to other people, and to the policyholder's own car too.
    /// </summary>
    Comprehensive,
}

/// <summary>
///     One car-insurance policy of NG Insurance.
/// </summary>
/// <param name="Excess">The part of each claim that the policyholder pays, in euros.</param>
/// <param name="CoverLimit">The most that NG Insurance pays for one claim, in euros.</param>
public sealed record Policy(
    string PolicyNumber,
    string HolderName,
    string CarMakeAndModel,
    string Plate,
    CoverType Cover,
    decimal Excess,
    decimal CoverLimit,
    DateOnly StartDate,
    DateOnly EndDate);
