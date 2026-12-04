using ClaimsAssistant.Core.Extraction;

namespace ClaimsAssistant.Evals;

/// <summary>
///     One test case: a report, and the record that a person says is right.
/// </summary>
/// <param name="Id">The number of the case.</param>
/// <param name="ReportDate">The day the driver sent the report.</param>
/// <param name="Text">What the driver wrote.</param>
/// <param name="Expected">The right record, or null if nobody has labelled this case yet.</param>
public sealed record EvalCase(int Id, DateOnly ReportDate, string Text, AccidentReport? Expected);
