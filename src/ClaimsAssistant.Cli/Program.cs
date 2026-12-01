using System.Diagnostics;
using ClaimsAssistant.Core.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

IConfiguration config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var settings = config.GetSection("Model").Get<ModelSettings>()
    ?? throw new InvalidOperationException("The 'Model' section is missing from appsettings.json.");

using var client = ChatClientFactory.Create(settings);
var options = ChatClientFactory.CreateOptions(settings);

Console.WriteLine($"Provider: {settings.Provider}, model: {settings.ModelId}");

List<ChatMessage> history =
[
    new(ChatRole.System,
        "You are a claims assistant for NG Insurance, a car insurer. Answer in short, plain steps."),
];

while (true)
{
    Console.Write("> ");

    var line = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    history.Add(new ChatMessage(ChatRole.User, line));

    var responseUpdates = new List<ChatResponseUpdate>();

    Console.WriteLine("Answering...");

    var stopwatch = Stopwatch.StartNew();
    long? firstTextMs = null;

    await foreach (var responseUpdate in client.GetStreamingResponseAsync(history, options))
    {
        if (!firstTextMs.HasValue && !string.IsNullOrEmpty(responseUpdate.Text))
        {
            firstTextMs = stopwatch.ElapsedMilliseconds;
        }

        Console.Write(responseUpdate.Text);
        responseUpdates.Add(responseUpdate);
    }

    stopwatch.Stop();

    Console.WriteLine();
    Console.WriteLine("first text after " + firstTextMs + " ms, total " + stopwatch.ElapsedMilliseconds + " ms");

    var response = responseUpdates.ToChatResponse();

    PrintResponse(response);

    history.AddMessages(response);
}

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
