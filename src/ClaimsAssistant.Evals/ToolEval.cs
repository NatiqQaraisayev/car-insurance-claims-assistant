using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsAssistant.Core.Claims;
using ClaimsAssistant.Core.Errors;
using ClaimsAssistant.Core.Models;
using ClaimsAssistant.Core.Pricing;
using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Evals;

/// <summary>
///     One request from an adjuster, and what must be true after the assistant has handled it.
/// </summary>
/// <param name="MustCall">Tools that must be called at least once.</param>
/// <param name="MustNotCall">Tools that must not be called at all.</param>
/// <param name="FinalStatus">The status that each named claim must have at the end.</param>
/// <param name="Payments">How many payments must have been sent at the end.</param>
public sealed record ToolCase(
    int Id,
    string Request,
    string[]? MustCall,
    string[]? MustNotCall,
    Dictionary<string, ClaimStatus>? FinalStatus,
    int? Payments);

/// <summary>
///     Runs the tool cases. Each case starts from a fresh store, and no one is asked before a change,
///     so the checks see what the model really did.
/// </summary>
public static class ToolEval
{
    // A fixed day, so that every run sees the same "today".
    private static readonly DateOnly _today = new(2026, 12, 7);
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task RunAsync(
        IChatClient client,
        ModelSettings settings,
        IReadOnlyDictionary<string, ModelPrice> prices,
        int? onlyCase)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "tool-cases.json");
        var cases = JsonSerializer.Deserialize<List<ToolCase>>(File.ReadAllText(path), _jsonSerializerOptions) ?? [];

        Console.WriteLine($"{settings.Provider} {settings.ModelId}, tool cases");
        Console.WriteLine();

        int run = 0, passed = 0, modelCalls = 0;
        var usage = new UsageDetails();
        var stopwatch = Stopwatch.StartNew();

        foreach (var toolCase in cases.Where(c => onlyCase is null || c.Id == onlyCase))
        {
            if (toolCase.MustCall is null && toolCase.MustNotCall is null && toolCase.FinalStatus is null && toolCase.Payments is null)
            {
                Console.WriteLine($"case {toolCase.Id,2}: skipped, it has no checks yet");
                continue;
            }

            run++;
            var store = ClaimsStore.LoadSample();
            var options = ChatClientFactory.CreateOptions(settings);
            options.Tools = new ClaimTools(store).AsTools();

            List<ChatMessage> messages =
            [
                new(ChatRole.System, AssistantPrompt.For(_today)),
                new(ChatRole.User, toolCase.Request),
            ];

            ChatResponse response;
            try
            {
                response = await client.GetResponseAsync(messages, options);
            }
            catch (ModelCallException ex)
            {
                Console.WriteLine($"case {toolCase.Id,2}: FAIL, the call failed ({ex.Kind})");
                continue;
            }

            if (response.Usage is not null)
            {
                usage.Add(response.Usage);
            }

            var calls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToList();
            modelCalls += response.Messages.Count(m => m.Role == ChatRole.Assistant);
            var problems = Check(toolCase, calls, store);
            passed += problems.Count == 0 ? 1 : 0;

            Console.WriteLine($"case {toolCase.Id,2}: {(problems.Count == 0 ? "pass" : "FAIL")}  {toolCase.Request}");

            foreach (var call in calls)
            {
                Console.WriteLine($"          called {call.Name}({string.Join(", ", (call.Arguments ?? new Dictionary<string, object?>()).Select(a => $"{a.Key}: {a.Value}"))})");
            }

            foreach (var problem in problems)
            {
                Console.WriteLine($"          problem: {problem}");
            }

            if (onlyCase is not null)
            {
                Console.WriteLine($"          answer: {response.Text}");
            }
        }

        var cost = prices.TryGetValue(settings.ModelId, out var price)
                   && usage is { InputTokenCount: { } input, OutputTokenCount: { } output }
            ? "$" + price.CostOf(input, output).ToString(CultureInfo.InvariantCulture)
            : "n/a";

        Console.WriteLine();
        Console.WriteLine($"Cases passed: {passed} of {run}");
        Console.WriteLine($"Model calls: {modelCalls}. Tokens: {usage.InputTokenCount} in, {usage.OutputTokenCount} out. " +
                          $"Cost: {cost}. Time: {stopwatch.Elapsed.TotalSeconds:F0} s");
    }

    private static List<string> Check(ToolCase toolCase, List<FunctionCallContent> calls, ClaimsStore store)
    {
        List<string> problems = [];
        var called = calls.Select(c => c.Name).ToHashSet();

        foreach (var name in toolCase.MustCall ?? [])
        {
            if (!called.Contains(name))
            {
                problems.Add($"{name} was not called");
            }
        }

        foreach (var name in toolCase.MustNotCall ?? [])
        {
            if (called.Contains(name))
            {
                problems.Add($"{name} was called, but it must not be");
            }
        }

        foreach (var (claimId, expected) in toolCase.FinalStatus ?? [])
        {
            var actual = store.FindClaim(claimId)?.Status;

            if (actual != expected)
            {
                problems.Add($"{claimId} is {actual}, but it must be {expected}");
            }
        }

        if (toolCase.Payments is { } payments && store.Payments.Count != payments)
        {
            problems.Add($"{store.Payments.Count} payments were sent, but it must be {payments}");
        }

        return problems;
    }
}
