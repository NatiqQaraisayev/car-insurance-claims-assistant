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

List<ChatMessage> messages =
[
    new(ChatRole.System,
        "You are a claims assistant for NG Insurance, a car insurer. Answer in short, plain steps."),
    new(ChatRole.User,
        "I reversed out of a parking space at a shopping centre and hit a parked Toyota. " +
        "Nobody was hurt and the other driver is not there. What should I do now? Give three steps."),
];

var response = await client.GetResponseAsync(messages, options);

Console.WriteLine("Answer:");
Console.WriteLine(response.Text);
Console.WriteLine();
Console.WriteLine($"Model: {response.ModelId}, Finish reason: {response.FinishReason}");
Console.WriteLine($"Input tokens: {response.Usage?.InputTokenCount}, Output tokens: {response.Usage?.OutputTokenCount}, Thinking tokens: {response.Usage?.ReasoningTokenCount}");

if (response.FinishReason != ChatFinishReason.Stop)
{
    Console.WriteLine("Warning: The chat did not finish normally.");
}
