namespace DevIntel.Infrastructure.Configurations;

public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    public bool Enabled { get; set; } = true;

    public string KeyPrefix { get; set; } =
        "devintel:v1:worldbank:wdi";

    public TimeSpan CountryCatalogExpiration { get; set; } =
        TimeSpan.FromHours(24);

    public TimeSpan IndicatorCatalogExpiration { get; set; } =
        TimeSpan.FromHours(24);

    public TimeSpan MetadataExpiration { get; set; } =
        TimeSpan.FromHours(24);

    public TimeSpan ObservationExpiration { get; set; } =
        TimeSpan.FromHours(6);

    public TimeSpan NegativeExpiration { get; set; } =
        TimeSpan.FromMinutes(5);

    public TimeSpan LocalCacheExpiration { get; set; } =
        TimeSpan.FromMinutes(15);

    public int MaximumPayloadBytes { get; set; } =
        16 * 1024 * 1024;

    public int MaximumKeyLength { get; set; } = 512;
}
