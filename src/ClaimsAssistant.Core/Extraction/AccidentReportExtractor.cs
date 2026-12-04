using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     Turns a driver's report into an AccidentReport.
/// </summary>
public sealed class AccidentReportExtractor(IChatClient client, ChatOptions options)
{
    /// <summary>
    ///     Reads one report.
    /// </summary>
    public async Task<ExtractionResult> ExtractAsync(
        string reportText,
        DateOnly reportDate,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        throw new NotImplementedException();
    }
}
