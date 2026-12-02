using ClaimsAssistant.Core.Errors;
using ClaimsAssistant.Core.Models;
using ClaimsAssistant.Core.Pricing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

IConfiguration config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var settings = config.GetSection("Model").Get<ModelSettings>()
    ?? throw new InvalidOperationException("The 'Model' section is missing from appsettings.json.");

var modelPrices = (config.GetSection("Prices").Get<List<ModelPrice>>() ?? []).ToDictionary(p => p.Model);

using var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddSimpleConsole(o =>
    {
        o.SingleLine = true;
        o.TimestampFormat = "HH:mm:ss ";
    }));

var costLogger = loggerFactory.CreateLogger<CostLoggingChatClient>();

using var client = ChatClientFactory.Create(settings)
    .AsBuilder()
    .Use(inner => new ErrorTranslatingChatClient(inner))      // first, so it is the outermost
    .UseLogging(loggerFactory)
    .Use(inner => new CostLoggingChatClient(inner, modelPrices, costLogger))
    .Build();

var options = ChatClientFactory.CreateOptions(settings);

Console.WriteLine($"Provider: {settings.Provider}, model: {settings.ModelId}");

List<ChatMessage> history =
[
    new(ChatRole.System,
        "You are a claims assistant for NG Insurance, a car insurer. Answer in short, plain steps."),
];

// Ctrl+C stops the answer that is being written. When no answer is being written, it ends the program.
CancellationTokenSource? currentAnswer = null;

Console.CancelKeyPress += (_, e) =>
{
    if (currentAnswer is { } answer)
    {
        e.Cancel = true;      // keep the program running
        answer.Cancel();
    }
};

while (true)
{
    Console.Write("> ");

    var line = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    var userMessage = new ChatMessage(ChatRole.User, line);

    var responseUpdates = new List<ChatResponseUpdate>();

    Console.WriteLine("Answering...");

    // Not disposed on purpose: it has no timer, and the Ctrl+C handler may still be using it.
    var answerCancellation = new CancellationTokenSource();
    currentAnswer = answerCancellation;

    try
    {
        await foreach (var responseUpdate in client.GetStreamingResponseAsync(
            [.. history, userMessage], options, answerCancellation.Token))
        {
            Console.Write(responseUpdate.Text);
            responseUpdates.Add(responseUpdate);
        }

        var response = responseUpdates.ToChatResponse();

        PrintResponse(response);

        // Only a finished turn goes into the history, question and answer together.
        // If the call fails, the history stays as it was before the turn.
        history.Add(userMessage);
        history.AddMessages(response);
    }
    catch (ModelCallException ex)
    {
        Console.WriteLine();
        Console.WriteLine(MessageFor(ex.Kind));
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine();
        Console.WriteLine("Cancelled. Please ask again.");
    }
    finally
    {
        currentAnswer = null;      // from here on, Ctrl+C ends the program again
    }
}

static string MessageFor(ModelErrorKind kind) => kind switch
{
    ModelErrorKind.WrongKey => "The API key is wrong. Check it in user secrets.",
    ModelErrorKind.ModelNotFound => "This model does not exist, or it is not downloaded. Check the model ID.",
    ModelErrorKind.RateLimited => "Too many requests. Wait a little and ask again.",
    ModelErrorKind.CannotConnect => "Cannot reach the model. Check that Ollama is running, or check your internet connection.",
    ModelErrorKind.TimedOut => "The model took too long. Ask again, or set the effort to None for Qwen.",
    ModelErrorKind.ProviderProblem => "The model's service has a problem. Try again in a minute.",
    ModelErrorKind.BadRequest => "The model did not accept the request. The log has the reason.",
    _ => "Something went wrong. The log has the details.",
};

static void PrintResponse(ChatResponse response)
{
    Console.WriteLine();
    Console.WriteLine($"Model: {response.ModelId}, Finish reason: {response.FinishReason}");
    Console.WriteLine($"Input tokens: {response.Usage?.InputTokenCount}, Output tokens: {response.Usage?.OutputTokenCount}, Thinking tokens: {response.Usage?.ReasoningTokenCount}");

    if (response.FinishReason != ChatFinishReason.Stop)
    {
        Console.WriteLine("Warning: The chat did not finish normally.");
    }
}
