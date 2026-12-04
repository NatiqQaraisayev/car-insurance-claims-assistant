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
        var systemMessage = new ChatMessage(ChatRole.System, AccidentReportPrompt.System);
        var userMessage = new ChatMessage(ChatRole.User, AccidentReportPrompt.User(reportText, reportDate));

        var response = await client.GetResponseAsync<AccidentReport>(
            [systemMessage, userMessage], options,
            cancellationToken: cancellationToken);

        if (response.FinishReason != ChatFinishReason.Stop)
        {
            return new ExtractionResult(null, [$"The model stopped before finishing."], 1, new UsageDetails());
        }

        if (response.TryGetResult(out var report))
        {
            return new ExtractionResult(report, [], 1, response.Usage ?? new UsageDetails());
        }

        return new ExtractionResult(
            null, ["The answer could not be read as an AccidentReport."],
            1, response.Usage ?? new UsageDetails());
    }
}
