using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClaimsAssistant.Core.Claims;

/// <summary>
///     The claims system, in memory. Every program run starts from the same invented data,
///     so a change made while you test is gone when the program ends.
/// </summary>
public sealed class ClaimsStore
{
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Lock _lock = new();
    private readonly Dictionary<string, Policy> _policies;
    private readonly Dictionary<string, Claim> _claims;
    private readonly List<Payment> _payments = [];

    private ClaimsStore(IEnumerable<Policy> policies, IEnumerable<Claim> claims)
    {
        _policies = policies.ToDictionary(p => p.PolicyNumber, StringComparer.OrdinalIgnoreCase);
        _claims = claims.ToDictionary(c => c.ClaimId, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     A new store with the invented policies and claims from claims.json.
    /// </summary>
    public static ClaimsStore LoadSample()
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream("ClaimsAssistant.Core.Claims.claims.json")
            ?? throw new InvalidOperationException("claims.json is not embedded in ClaimsAssistant.Core.");

        var data = JsonSerializer.Deserialize<SampleData>(stream, _jsonSerializerOptions)
            ?? throw new InvalidOperationException("claims.json is empty.");

        return new ClaimsStore(data.Policies, data.Claims);
    }

    public Policy? FindPolicy(string policyNumber)
    {
        lock (_lock)
        {
            return _policies.GetValueOrDefault(policyNumber.Trim());
        }
    }

    public Claim? FindClaim(string claimId)
    {
        lock (_lock)
        {
            return _claims.GetValueOrDefault(claimId.Trim());
        }
    }

    /// <summary>
    ///     Saves a changed claim. If it is now Paid and was not Paid before, a payment is sent.
    /// </summary>
    public void Save(Claim claim)
    {
        lock (_lock)
        {
            var before = _claims[claim.ClaimId];
            _claims[claim.ClaimId] = claim;

            if (claim.Status == ClaimStatus.Paid && before.Status != ClaimStatus.Paid)
            {
                _payments.Add(new Payment(claim.ClaimId, claim.ApprovedAmount ?? 0));
            }
        }
    }

    /// <summary>
    ///     Every payment sent since the store was loaded.
    /// </summary>
    public IReadOnlyList<Payment> Payments
    {
        get
        {
            lock (_lock)
            {
                return [.. _payments];
            }
        }
    }

    private sealed record SampleData(List<Policy> Policies, List<Claim> Claims);
}
