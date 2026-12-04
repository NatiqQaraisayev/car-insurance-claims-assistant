using System.Globalization;
using ClaimsAssistant.Core.Extraction;

namespace ClaimsAssistant.Evals;

/// <summary>
///     How one field of the answer compares with the expected value.
/// </summary>
public enum FieldResult
{
    Correct,

    /// <summary>
    ///     The report says nothing, but the model gave a value.
    /// </summary>
    Invented,

    /// <summary>
    ///     The report gives a value, but the model gave none.
    /// </summary>
    Missed,

    /// <summary>
    ///     Both have a value, and they are different.
    /// </summary>
    Wrong,
}

/// <summary>
///     The result for one field of one case.
/// </summary>
public sealed record FieldScore(string Field, FieldResult Result, string? Expected, string? Actual);

/// <summary>
///     Compares the model's record with the expected one, field by field.
/// </summary>
public static class ReportScorer
{
    public static IReadOnlyList<FieldScore> Score(AccidentReport expected, AccidentReport? actual)
    {
        if (actual is null)
        {
            // Return all fields as missed.
            return [.. Score(expected, expected).Select(s => s with { Result = FieldResult.Missed, Actual = null })];
        }

        List<FieldScore> scores =
        [
            Compare("IsAccidentReport", Text(expected.IsAccidentReport), Text(actual.IsAccidentReport), Same),
            Compare("AccidentDate", expected.AccidentDate?.ToString("O"), actual.AccidentDate?.ToString("O"), Same),
        ];

        // The order of the vehicles in the answer is not a fact about the accident, so sort both lists
        // the same way first: the reporter's vehicle, then the others in their own order.
        var expectedVehicles = expected.Vehicles.OrderBy(v => v.Role).ToList();
        var actualVehicles = actual.Vehicles.OrderBy(v => v.Role).ToList();

        return scores;
    }

    private static FieldScore Compare(string field, string? expected, string? actual, Func<string, string, bool> same)
    {
        throw new NotImplementedException();
    }

    private static bool Same(string expected, string actual) =>
        string.Equals(expected.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool Contains(string expected, string actual) =>
        actual.Contains(expected, StringComparison.OrdinalIgnoreCase);

    private static bool SamePlate(string expected, string actual) =>
        Same(expected.Replace(" ", ""), actual.Replace(" ", "").Replace("-", ""));

    private static string? Text(object? value) => Convert.ToString(value, CultureInfo.InvariantCulture);

    // The order of the areas does not matter. No damage becomes an empty text, which counts as "no value".
    private static string Areas(VehicleInAccident vehicle) =>
        string.Join(", ", vehicle.DamagedAreas.Distinct().Order());
}
