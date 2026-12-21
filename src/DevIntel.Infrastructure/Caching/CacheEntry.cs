namespace DevIntel.Infrastructure.Caching;

public sealed record CacheEntry<T>(
    bool Found,
    T? Value)
    where T : class
{
    public static CacheEntry<T> From(T? value)
        => new(value is not null, value);
}