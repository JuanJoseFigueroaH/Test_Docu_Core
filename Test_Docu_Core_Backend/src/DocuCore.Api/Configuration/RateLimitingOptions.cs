namespace DocuCore.Api.Configuration;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int GlobalPermitLimit { get; set; } = 500;

    public int GlobalWindowSeconds { get; set; } = 10;

    public int GlobalQueueLimit { get; set; } = 50;

    public int WritePermitLimit { get; set; } = 200;

    public int WriteWindowSeconds { get; set; } = 10;
}
