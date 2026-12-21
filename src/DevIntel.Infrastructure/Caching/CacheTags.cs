namespace DevIntel.Infrastructure.Caching;

public static class CacheTags
{
    public static string All(string prefix)
        => $"{prefix}:all";

    public static string Countries(string prefix)
        => $"{prefix}:tag:countries";

    public static string Indicators(string prefix)
        => $"{prefix}:tag:indicators";

    public static string Observations(string prefix)
        => $"{prefix}:tag:observations";
}