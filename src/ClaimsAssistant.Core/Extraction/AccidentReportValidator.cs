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

        if (report.AccidentDate > reportDate)
        {
            problems.Add($"accidentDate {report.AccidentDate:yyyy-MM-dd} is after the report date {reportDate:yyyy-MM-dd}.");
        }

        return problems;
    }
}
