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
            Compare("AccidentTime", Text(expected.AccidentTime), Text(actual.AccidentTime), Same),
            Compare("Place", expected.Place, actual.Place, Contains),
            Compare("AnyoneInjured", Text(expected.AnyoneInjured), Text(actual.AnyoneInjured), Same),
            Compare("PoliceInformed", Text(expected.PoliceInformed), Text(actual.PoliceInformed), Same),
            Compare("VehicleCount", Text(expected.Vehicles.Length), Text(actual.Vehicles.Length), Same),
        ];

        // The order of the vehicles in the answer is not a fact about the accident, so sort both lists
        // the same way first: the reporter's vehicle, then the others in their own order.
        var expectedVehicles = expected.Vehicles.OrderBy(v => v.Role).ToList();
        var actualVehicles = actual.Vehicles.OrderBy(v => v.Role).ToList();

        for (var i = 0; i < expectedVehicles.Count; i++)
        {
            var e = expectedVehicles[i];
            var prefix = $"Vehicles[{i}].";

            if (i >= actualVehicles.Count)
            {
                scores.Add(new FieldScore(prefix + "Role", FieldResult.Missed, Text(e.Role), null));
                scores.Add(new FieldScore(prefix + "MakeAndModel", FieldResult.Missed, e.MakeAndModel, null));
                scores.Add(new FieldScore(prefix + "Plate", FieldResult.Missed, e.Plate, null));
                scores.Add(new FieldScore(prefix + "DamagedAreas", FieldResult.Missed, Areas(e), null));
                continue;
            }

            var a = actualVehicles[i];
            scores.Add(Compare(prefix + "Role", Text(e.Role), Text(a.Role), Same));
            scores.Add(Compare(prefix + "MakeAndModel", e.MakeAndModel, a.MakeAndModel, Contains));
            scores.Add(Compare(prefix + "Plate", e.Plate, a.Plate, SamePlate));
            scores.Add(Compare(prefix + "DamagedAreas", Areas(e), Areas(a), Same));
        }

        return scores;
    }

    private static FieldScore Compare(string field, string? expected, string? actual, Func<string, string, bool> same)
    {
        if (string.IsNullOrEmpty(expected) && string.IsNullOrEmpty(actual))
        {
            return new FieldScore(field, FieldResult.Correct, expected, actual);
        }

        if (string.IsNullOrEmpty(expected) && !string.IsNullOrEmpty(actual))
        {
            return new FieldScore(field, FieldResult.Invented, expected, actual);
        }
        if (!string.IsNullOrEmpty(expected) && string.IsNullOrEmpty(actual))
        {
            return new FieldScore(field, FieldResult.Missed, expected, actual);
        }

        var fieldResult = same(expected ?? string.Empty, actual ?? string.Empty)
            ? FieldResult.Correct
            : FieldResult.Wrong;

        return new FieldScore(field, fieldResult, expected, actual);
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
