using System.Globalization;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     Checks what the JSON schema cannot check.
/// </summary>
public static class AccidentReportValidator
{
    /// <summary>
    ///     Returns one clear sentence for each problem.
    ///     An empty list means that the record passed.
    /// </summary>
    public static IReadOnlyList<string> Validate(
        AccidentReport report,
        string reportText,
        DateOnly reportDate)
    {
        List<string> problems = [];

        // An accident can not happen after the day it was reported.
        if (report.AccidentDate > reportDate)
        {
            problems.Add($"accidentDate {report.AccidentDate:yyyy-MM-dd} is after the report date {reportDate:yyyy-MM-dd}.");
        }

        // AccidentTime is null, or a clock time in the form HH:mm.
        if (report.AccidentTime is not null &&
            !TimeOnly.TryParseExact(report.AccidentTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            problems.Add($"accidentTime '{report.AccidentTime}' is not a clock time as HH:mm, for example 17:05. Use null when the report gives no clock time.");
        }

        // An accident report has exactly one vehicle with the role Reporter.
        var reporters = report.Vehicles.Count(v => v.Role == VehicleRole.Reporter);
        if (report.IsAccidentReport && reporters != 1)
        {
            problems.Add($"The record has {reporters} vehicles with the role Reporter, but an accident report has exactly one: the writer's own vehicle.");
        }

        // When isAccidentReport is false, vehicles is empty.
        if (!report.IsAccidentReport && report.Vehicles.Length > 0)
        {
            problems.Add("isAccidentReport is false, but vehicles is not empty. One of the two is wrong.");
        }

        // Every plate is in the text of the report.
        var text = Normalize(reportText);
        foreach (var plate in report.Vehicles.Select(v => v.Plate).Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            if (!text.Contains(Normalize(plate!), StringComparison.Ordinal))
            {
                problems.Add($"The plate '{plate}' is not in the report. Use null when the report does not give the full plate.");
            }
        }

        return problems;
    }

    // Only letters and digits, in upper case: "NA 1187" and "na-1187" are the same.
    private static string Normalize(string text) =>
        new string([.. text.Where(char.IsLetterOrDigit)]).ToUpperInvariant();
}
