using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace ClaimsAssistant.Core.Pricing;

/// <summary>
///     Middleware that writes one log line for every model call: provider, model, tokens, cost,
///     time and finish reason. Works for normal and streaming calls.
/// </summary>
public sealed partial class CostLoggingChatClient(
    IChatClient innerClient,
    IReadOnlyDictionary<string, ModelPrice> prices,
    ILogger<CostLoggingChatClient> logger) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        ChatResponse? response = null;

        try
        {
            response = await base.GetResponseAsync(messages, options, cancellationToken);

            return response;
        }
        finally
        {
            // Runs after a failed or cancelled call too. Then there is no response.
            LogCall(response?.ModelId, response?.Usage, stopwatch.ElapsedMilliseconds, null, response?.FinishReason?.Value);
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        long? firstTextMs = null;
        var usageDetails = new UsageDetails();
        string? modelId = null;
        string? finishReason = null;

        try
        {
            await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
            {
                if (!firstTextMs.HasValue && !string.IsNullOrEmpty(update.Text))
                {
                    firstTextMs = stopwatch.ElapsedMilliseconds;
                }

                modelId ??= update.ModelId;
                finishReason ??= update.FinishReason?.Value;

                var usageContents = update.Contents.OfType<UsageContent>();

                foreach (var usageContent in usageContents)
                {
                    usageDetails.Add(usageContent.Details);
                }

                yield return update;
            }
        }
        finally
        {
            // Runs after an error, a cancelled call, and when the caller stops reading early too.
            LogCall(modelId, usageDetails, stopwatch.ElapsedMilliseconds, firstTextMs, finishReason);
        }
    }

    private void LogCall(string? modelId, UsageDetails? usage, long totalTime, long? timeToFirstText, string? finishReason)
    {
        var metadata = InnerClient.GetService<ChatClientMetadata>();

        modelId ??= metadata?.DefaultModelId ?? "Unknown";

        // No price, or no token counts: the cost is unknown, and "unknown" must not look like "free".
        var cost = prices.TryGetValue(modelId, out var price)
                   && usage is { InputTokenCount: { } inputTokens, OutputTokenCount: { } outputTokens }
            ? price.CostOf(inputTokens, outputTokens).ToString(CultureInfo.InvariantCulture)
            : "n/a";

        LogModelCall(
            metadata?.ProviderName ?? "Unknown",
            modelId,
            usage?.InputTokenCount,
            usage?.OutputTokenCount,
            usage?.ReasoningTokenCount,
            cost,
            totalTime,
            timeToFirstText,
            finishReason ?? "not finished");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Provider: {Provider}, Model: {ModelId}, Input tokens: {InputTokens}, Output tokens: {OutputTokens}, Thinking tokens: {ThinkingTokens}, Cost: {Cost}, Total time: {TotalTime} ms, Time to first text: {TimeToFirstText} ms, Finish reason: {FinishReason}")]
    partial void LogModelCall(string provider, string modelId, long? inputTokens, long? outputTokens, long? thinkingTokens, string cost, long totalTime, long? timeToFirstText, string finishReason);
}
