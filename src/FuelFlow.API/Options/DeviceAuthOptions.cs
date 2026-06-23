namespace FuelFlow.Options;

public sealed class DeviceAuthOptions
{
    public const string SectionName = "DeviceAuth";
    public bool Enabled { get; set; } = false;

    public int ChallengeExpirySeconds { get; set; } = 30;

    public int SignatureNonceTtlSeconds { get; set; } = 60;

    public int TimestampToleranceMs { get; set; } = 300000; // 5 minutes

    public bool AllowDevelopmentBypass { get; set; } = true;

    /// <summary>
    /// List of endpoint patterns that require device signatures in production.
    /// Supports wildcards: "/api/orders/*", "/api/device/*"
    /// Empty list means no endpoints require signatures.
    /// </summary>
    public List<string> RequireSignatureForEndpoints { get; set; } = new()
    {
        "/api/orders/checkout",
        "/api/auth/device/*"
    };
}
