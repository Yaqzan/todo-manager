namespace TodoApi.Infrastructure;

/// <summary>Bound from the "RateLimiting" section of appsettings.json.</summary>
public class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    public int PermitLimit { get; set; } = 100;

    public int WindowSeconds { get; set; } = 60;
}
