using System.ComponentModel;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     Whose vehicle it is.
/// </summary>
public enum VehicleRole
{
    Reporter,
    OtherParty,
}

/// <summary>
///     The part of a vehicle that is damaged.
/// </summary>
public enum DamageArea
{
    Front,
    Rear,
    LeftSide,
    RightSide,
    Roof,
    Windscreen,
    Other,
}

/// <summary>
///     One vehicle in the accident.
/// </summary>
public sealed record VehicleInAccident(
    [property: Description("Reporter for the car of the person who wrote the report. OtherParty for every other vehicle.")]
    VehicleRole Role,

    [property: Description("Only the make and model, as written, for example 'Toyota Corolla'. Not the colour or the type of vehicle. null if the report does not say.")]
    string? MakeAndModel,

    [property: Description("The full number plate, exactly as written. null if the report does not give the full plate.")]
    string? Plate,

    [property: Description("The parts that the report says are damaged. Empty if the report names no damage on this vehicle.")]
    DamageArea[] DamagedAreas);

/// <summary>
///     The facts from a driver's report.
/// </summary>
public sealed record AccidentReport(
    [property: Description("true if the message reports damage to a vehicle or an injury. false for anything else, such as a question about a policy.")]
    bool IsAccidentReport,

    [property: Description("The date of the accident. Work out words such as 'yesterday' from the report date. null if the report does not say the exact day.")]
    DateOnly? AccidentDate,

    [property: Description("The time of the accident. Format: HH:mm, 24-hour")]
    string? AccidentTime,

    [property: Description("Where it happened, in the words of the report. null if the report does not say.")]
    string? Place,

    [property: Description("Whether anyone was injured. null if the report does not say.")]
    bool? AnyoneInjured,

    [property: Description("Whether the police were informed. null if the report does not say.")]
    bool? PoliceInformed,

    [property: Description("Every vehicle in the accident, in the order of the report. Bicycles are not vehicles. Empty if the message does not report an accident.")]
    VehicleInAccident[] Vehicles);
