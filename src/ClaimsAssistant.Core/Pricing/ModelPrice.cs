namespace ClaimsAssistant.Core.Pricing;

/// <summary>
///     The price of one model, in US dollars per million tokens. Bound from the "Prices" list.
/// </summary>
public sealed class ModelPrice
{
    /// <summary>
    ///     The model ID exactly as the response reports it, for example "claude-haiku-5-5".
    /// </summary>
    public string Model { get; set; } = "";

    public decimal InputPerMillion { get; set; }

    public decimal OutputPerMillion { get; set; }

    /// <summary>
    ///     The cost in US dollars of one call with these token counts.
    /// </summary>
    public decimal CostOf(long inputTokens, long outputTokens)
    {
        var inputCost = inputTokens * InputPerMillion / 1_000_000M;
        var outputCost = outputTokens * OutputPerMillion / 1_000_000M;

        return inputCost + outputCost;
    }
}
