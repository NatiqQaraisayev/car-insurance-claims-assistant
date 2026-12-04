using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Core.Extraction;

/// <summary>
///     What came out of one extraction.
/// </summary>
/// <param name="Report">The record, or null if no usable record came back.</param>
/// <param name="Problems">What is still wrong. Empty when everything is fine.</param>
/// <param name="Attempts">How many model calls it took.</param>
/// <param name="Usage">The tokens of all the calls together.</param>
public sealed record ExtractionResult(
    AccidentReport? Report,
    IReadOnlyList<string> Problems,
    int Attempts,
    UsageDetails Usage)
{
    /// <summary>
    ///     true when a person must check this report before anyone uses it.
    /// </summary>
    public bool NeedsReview => Report is null || Problems.Count > 0;
}
