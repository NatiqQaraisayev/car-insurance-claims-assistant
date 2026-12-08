using ClaimsAssistant.Core.Errors;
using ClaimsAssistant.Core.Pricing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace ClaimsAssistant.Core.Models;

/// <summary>
///     Builds the full model client: the provider's client with every middleware around it.
///     Every program in the solution gets its client from here.
/// </summary>
public static class ModelPipeline
{
    public static IChatClient Create(
        ModelSettings settings,
        IReadOnlyDictionary<string, ModelPrice> prices,
        ILoggerFactory loggerFactory)
    {
        var costLogger = loggerFactory.CreateLogger<CostLoggingChatClient>();

        return ChatClientFactory.Create(settings)
            .AsBuilder()
            .Use(inner => new ErrorTranslatingChatClient(inner))
            .UseFunctionInvocation(loggerFactory, invoker => invoker.MaximumIterationsPerRequest = settings.MaxToolRounds)
            .UseLogging(loggerFactory)
            .Use(inner => new CostLoggingChatClient(inner, prices, costLogger))
            .Build();
    }
}
