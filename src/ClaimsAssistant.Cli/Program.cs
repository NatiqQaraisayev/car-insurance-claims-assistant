using Anthropic.Exceptions;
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

var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddSimpleConsole(o =>
    {
        o.SingleLine = true;
        o.TimestampFormat = "HH:mm:ss ";
    }));

var costLogger = loggerFactory.CreateLogger<CostLoggingChatClient>();

var client = ChatClientFactory.Create(settings)
    .AsBuilder()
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

    try
    {
        await foreach (var responseUpdate in client.GetStreamingResponseAsync([.. history, userMessage], options))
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
    catch (AnthropicBadRequestException)
    {
        Console.WriteLine("Bad Request. Try again.");
    }
    catch (AnthropicUnauthorizedException)
    {
        Console.WriteLine("Unauthorized. Check your API key.");
    }
    catch (AnthropicNotFoundException)
    {
        Console.WriteLine("Model Not Found. Check the model ID.");
    }
    catch (AnthropicRateLimitException)
    {
        Console.WriteLine("Rate Limit Exceeded. Slow down your requests.");
    }
    catch (Anthropic5xxException)
    {
        Console.WriteLine("Server Error. Try again later.");
    }
    catch (AnthropicIOException)
    {
        Console.WriteLine("Network Error. Check your connection.");
    }
    catch (AnthropicSseException)
    {
        Console.WriteLine("Streaming Error. Try again.");
    }
    catch (AnthropicApiException)
    {
        Console.WriteLine("API Error. Check your request and try again.");
    }
    catch (Exception)
    {
        Console.WriteLine("An unexpected error occurred. Please try again.");
    }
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
