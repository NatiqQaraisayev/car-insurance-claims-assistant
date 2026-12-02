using Anthropic;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace ClaimsAssistant.Core.Models;

/// <summary>
///     Creates the IChatClient for the provider named in the settings.
/// </summary>
public static class ChatClientFactory
{
    public static IChatClient Create(ModelSettings settings) => settings.Provider switch
    {
        "Ollama" => new OllamaApiClient(
            new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
                BaseAddress = new Uri(settings.Endpoint)
            }, settings.ModelId),

        "Anthropic" => new AnthropicClient
        {
            ApiKey = string.IsNullOrWhiteSpace(settings.ApiKey)
                    ? throw new InvalidOperationException(
                        "No Anthropic key.")
                    : settings.ApiKey,
            MaxRetries = settings.MaxRetries,
        }
        .AsIChatClient(settings.ModelId),

        _ => throw new InvalidOperationException(
            $"Unknown provider '{settings.Provider}'. Use 'Ollama' or 'Anthropic'."),
    };

    /// <summary>
    ///     Builds the options for one call from the settings.
    /// </summary>
    public static ChatOptions CreateOptions(ModelSettings settings) => new()
    {
        MaxOutputTokens = settings.MaxOutputTokens,
        Reasoning = string.IsNullOrWhiteSpace(settings.ReasoningEffort)
            ? null
            : new ReasoningOptions { Effort = Enum.Parse<ReasoningEffort>(settings.ReasoningEffort, ignoreCase: true) },
    };
}
