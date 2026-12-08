using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsAssistant.Core.Errors;
using ClaimsAssistant.Core.Extraction;
using ClaimsAssistant.Core.Models;
using ClaimsAssistant.Core.Pricing;
using ClaimsAssistant.Evals;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

IConfiguration config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var settings = config.GetSection("Model").Get<ModelSettings>()
    ?? throw new InvalidOperationException("The 'Model' section is missing from appsettings.json.");

var prices = (config.GetSection("Prices").Get<List<ModelPrice>>() ?? []).ToDictionary(p => p.Model);

var set = config["Set"] ?? "dev";

int? onlyCase = int.TryParse(config["Case"], out var id) ? id : null;

using var loggerFactory = LoggerFactory.Create(builder => builder
    .AddSimpleConsole(o => o.SingleLine = true)
    .SetMinimumLevel(LogLevel.Warning));

using var client = ModelPipeline.Create(settings, prices, loggerFactory);

// --Suite=tools runs the tool cases instead of the accident reports.
if (config["Suite"] == "tools")
{
    await ToolEval.RunAsync(client, settings, prices, onlyCase);
    return;
}

var extractor = new AccidentReportExtractor(
    client,
    ChatClientFactory.CreateOptions(settings),
    maxAttempts: int.TryParse(config["MaxAttempts"], out var max) ? max : 2);

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    WriteIndented = true,
    Converters = { new JsonStringEnumConverter() },
};
var path = Path.Combine(AppContext.BaseDirectory, "data", $"accident-reports.{set}.json");
var cases = JsonSerializer.Deserialize<List<EvalCase>>(File.ReadAllText(path), jsonOptions) ?? [];

if (onlyCase is not null)
{
    cases = [.. cases.Where(c => c.Id == onlyCase)];
}

Console.WriteLine($"{settings.Provider} {settings.ModelId}, effort {(string.IsNullOrWhiteSpace(settings.ReasoningEffort) ? "default" : settings.ReasoningEffort)}, set '{set}'");
Console.WriteLine();

List<FieldScore> allScores = [];
var usage = new UsageDetails();
int run = 0, fullyRight = 0, needsReview = 0, repaired = 0, failed = 0;
var stopwatch = Stopwatch.StartNew();

foreach (var evalCase in cases)
{
    if (evalCase.Expected is null && onlyCase is null)
    {
        Console.WriteLine($"case {evalCase.Id,2}: skipped, it has no expected record yet");
        continue;
    }

    run++;

    ExtractionResult result;

    try
    {
        result = await extractor.ExtractAsync(evalCase.Text, evalCase.ReportDate);
    }
    catch (ModelCallException ex)
    {
        failed++;
        Console.WriteLine($"case {evalCase.Id,2}: the call failed ({ex.Kind})");
        continue;
    }

    usage.Add(result.Usage);
    needsReview += result.NeedsReview ? 1 : 0;
    repaired += result.Attempts > 1 && !result.NeedsReview ? 1 : 0;

    if (onlyCase is not null)
    {
        Console.WriteLine(JsonSerializer.Serialize(result.Report, jsonOptions));
        Console.WriteLine($"Attempts: {result.Attempts}");
    }

    foreach (var problem in result.Problems)
    {
        Console.WriteLine($"case {evalCase.Id,2}: needs review: {problem}");
    }

    if (evalCase.Expected is null)
    {
        continue;
    }

    var scores = ReportScorer.Score(evalCase.Expected, result.Report);
    allScores.AddRange(scores);
    var mistakes = scores.Where(s => s.Result != FieldResult.Correct).ToList();
    fullyRight += mistakes.Count == 0 ? 1 : 0;

    Console.WriteLine(
        $"case {evalCase.Id,2}: {(mistakes.Count == 0 ? "all right" : $"{mistakes.Count} wrong")}" +
        (result.Attempts > 1 ? $" ({result.Attempts} attempts)" : ""));

    foreach (var m in mistakes)
    {
        Console.WriteLine($"          {m.Field}: {m.Result}. Expected '{m.Expected}', got '{m.Actual}'");
    }
}

stopwatch.Stop();

Console.WriteLine();
Console.WriteLine($"{"Field",-26}{"Correct",8}{"Invented",10}{"Missed",8}{"Wrong",7}{"Total",7}");

foreach (var field in allScores.GroupBy(s => s.Field))
{
    int Count(FieldResult r) => field.Count(s => s.Result == r);

    Console.WriteLine(
        $"{field.Key,-26}{Count(FieldResult.Correct),8}{Count(FieldResult.Invented),10}" +
        $"{Count(FieldResult.Missed),8}{Count(FieldResult.Wrong),7}{field.Count(),7}");
}

var correct = allScores.Count(s => s.Result == FieldResult.Correct);

var cost = prices.TryGetValue(settings.ModelId, out var price)
           && usage is { InputTokenCount: { } input, OutputTokenCount: { } output }
    ? "$" + price.CostOf(input, output).ToString(CultureInfo.InvariantCulture)
    : "n/a";

Console.WriteLine();
Console.WriteLine($"Fields correct:  {correct} of {allScores.Count}" +
                  (allScores.Count > 0 ? $" ({100.0 * correct / allScores.Count:F1}%)" : ""));

Console.WriteLine($"Mistakes:        {allScores.Count(s => s.Result == FieldResult.Invented)} invented, " +
                  $"{allScores.Count(s => s.Result == FieldResult.Missed)} missed, " +
                  $"{allScores.Count(s => s.Result == FieldResult.Wrong)} wrong");

Console.WriteLine($"Cases all right: {fullyRight} of {run}");
Console.WriteLine($"Repaired: {repaired}, needs review: {needsReview}, failed calls: {failed}");
Console.WriteLine($"Tokens: {usage.InputTokenCount} in, {usage.OutputTokenCount} out. Cost: {cost}. " +
                  $"Time: {stopwatch.Elapsed.TotalSeconds:F0} s");
