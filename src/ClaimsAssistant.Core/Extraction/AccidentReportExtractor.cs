using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     Turns a driver's report into an AccidentReport.
/// </summary>
/// <param name="maxAttempts">The first try plus the repairs. 2 means one repair.</param>
public sealed class AccidentReportExtractor(IChatClient client, ChatOptions options, int maxAttempts = 2)
{
    /// <summary>
    ///     Reads one report. If the record fails the checks, it asks the model once more.
    ///     Problems that are left go into the result, so that a person can check the record.
    /// </summary>
    public async Task<ExtractionResult> ExtractAsync(
        string reportText,
        DateOnly reportDate,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> messages =
        [
            new(ChatRole.System, AccidentReportPrompt.System),
            new(ChatRole.User, AccidentReportPrompt.User(reportText, reportDate)),
        ];

        var usage = new UsageDetails();

        for (var attempt = 1; ; attempt++)
        {
            var response = await client.GetResponseAsync<AccidentReport>(
                messages, options, cancellationToken: cancellationToken);

            if (response.Usage is not null)
            {
                usage.Add(response.Usage);
            }

            if (response.FinishReason != ChatFinishReason.Stop)
            {
                return new ExtractionResult(
                    null, [$"The model stopped before finishing ({response.FinishReason})."],
                    attempt, usage);
            }

            var report = response.TryGetResult(out var result) ? result : null;

            var problems = report is null
                ? ["The answer could not be read as an AccidentReport."]
                : AccidentReportValidator.Validate(report, reportText, reportDate);

            if (problems.Count == 0 || attempt >= maxAttempts)
            {
                return new ExtractionResult(report, problems, attempt, usage);
            }

            messages.AddMessages(response);
            messages.Add(new ChatMessage(ChatRole.User, RepairRequest(problems)));
        }
    }

    private static string RepairRequest(IReadOnlyList<string> problems) =>
        $"""
         Your answer failed these checks:
         {string.Join(Environment.NewLine, problems.Select(p => "- " + p))}
         Read the report again and send the whole record again. Change only what the report supports.
         If the report really says this, keep it.
         """;
}
