using System.Globalization;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     The text that the extractor sends to the model.
/// </summary>
public static class AccidentReportPrompt
{
    /// <summary>
    ///     The rules. The same for every report.
    /// </summary>
    public const string System =
        "Read the accident report and fill in the record.";

    /// <summary>
    ///     The data. Different for every report, and always inside tags.
    /// </summary>
    public static string User(string reportText, DateOnly reportDate) =>
        $"""
         <report_date>
            {reportDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}
         </report_date>
         <report>
            {reportText}
         </report>
         """;
}
