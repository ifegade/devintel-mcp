namespace DevIntel.Providers.WorldBank.Configurations;

public sealed class WorldBankOptions
{
    public const string SectionName = "WorldBank";

    public string BaseUrl { get; set; } =
        "https://api.worldbank.org/v2/";

    public int PageSize { get; set; } = 500;

    public int MaxPages { get; set; } = 100;

    public int SourceId { get; set; } = 2;
}