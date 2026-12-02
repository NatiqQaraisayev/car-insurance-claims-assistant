using System.Net;
using System.Runtime.CompilerServices;
using Anthropic.Exceptions;
using Microsoft.Extensions.AI;

namespace ClaimsAssistant.Core.Errors;

/// <summary>
///     Middleware that turns every provider's exceptions into one ModelCallException.
///     Add it first in the pipeline, so that it is the outermost layer.
/// </summary>
public sealed class ErrorTranslatingChatClient(IChatClient innerClient) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception ex) when (!IsRealCancellation(ex, cancellationToken))
        {
            throw new ModelCallException(KindOf(ex), ex);
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using IAsyncEnumerator<ChatResponseUpdate> stream = base
            .GetStreamingResponseAsync(messages, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            try
            {
                if (!await stream.MoveNextAsync())
                {
                    break;
                }
            }
            catch (Exception ex) when (!IsRealCancellation(ex, cancellationToken))
            {
                throw new ModelCallException(KindOf(ex), ex);
            }

            yield return stream.Current;      // outside the try: C# does not allow it inside
        }

        // OllamaSharp ends a cancelled stream without an exception, so check for it here.
        cancellationToken.ThrowIfCancellationRequested();
    }

    // A real cancellation: somebody cancelled the token, and the call ended because of it.
    private static bool IsRealCancellation(Exception ex, CancellationToken cancellationToken) =>
        ex is OperationCanceledException && cancellationToken.IsCancellationRequested;

    private static ModelErrorKind KindOf(Exception ex) => ex switch
    {
        // Anthropic: the most specific types first.
        AnthropicUnauthorizedException => ModelErrorKind.WrongKey,
        AnthropicNotFoundException => ModelErrorKind.ModelNotFound,
        AnthropicRateLimitException => ModelErrorKind.RateLimited,
        Anthropic5xxException or AnthropicSseException => ModelErrorKind.ProviderProblem,
        AnthropicIOException => ModelErrorKind.CannotConnect,
        AnthropicApiException => ModelErrorKind.BadRequest,

        // Ollama: plain .NET exceptions.
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } => ModelErrorKind.ModelNotFound,
        HttpRequestException { StatusCode: null } => ModelErrorKind.CannotConnect,
        HttpRequestException => ModelErrorKind.ProviderProblem,

        // Real cancellations never get here, so this is a timeout.
        OperationCanceledException => ModelErrorKind.TimedOut,

        _ => ModelErrorKind.Unknown,
    };
}
