namespace ClaimsAssistant.Core.Errors;

/// <summary>
///     Why a model call failed, in words that do not depend on the provider.
/// </summary>
public enum ModelErrorKind
{
    BadRequest,
    WrongKey,
    ModelNotFound,
    RateLimited,
    ProviderProblem,
    CannotConnect,
    TimedOut,
    Unknown,
}

/// <summary>
///     The one exception the app sees when a model call fails, whatever the provider.
/// </summary>
public sealed class ModelCallException(ModelErrorKind kind, Exception innerException)
    : Exception($"The model call failed ({kind}).", innerException)
{
    public ModelErrorKind Kind { get; } = kind;
}
