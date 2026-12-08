namespace ClaimsAssistant.Core.Models;

/// <summary>
///     Which model to call, and how. Bound from the "Model" section of the settings.
/// </summary>
public sealed class ModelSettings
{
    /// <summary>
    ///     "Ollama" or "Anthropic".
    /// </summary>
    public string Provider { get; set; } = "Ollama";

    /// <summary>
    ///     For example "qwen3.5:4b", "claude-haiku-5-5" or "claude-opus-5-5".
    /// </summary>
    public string ModelId { get; set; } = "qwen3.5:4b";

    /// <summary>
    ///     Ollama's address. Not used for Anthropic.
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>
    ///     Anthropic's key. Comes from user secrets, never from appsettings.json.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    ///     The most tokens the answer may use, thinking included.
    /// </summary>
    public int MaxOutputTokens { get; set; } = 4000;

    /// <summary>
    ///     How many times the Anthropic SDK retries a failed call (its default is 2).
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    ///     How long an Ollama call may wait for the reply to start, in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    ///     Optional: "None", "Low", "Medium", "High" or "ExtraHigh". Empty means the model's default.
    /// </summary>
    public string? ReasoningEffort { get; set; }

    /// <summary>
    ///     Only for Ollama. Claude ignores it.
    /// </summary>
    public float? Temperature { get; set; }

    /// <summary>
    ///     The most rounds of tool calls for one question. After the last round, the model gets one
    ///     more call without tools, so it must answer in words.
    /// </summary>
    public int MaxToolRounds { get; set; } = 5;
}
