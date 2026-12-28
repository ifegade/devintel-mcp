namespace DevIntel.Infrastructure.Caching;

public enum CacheLookupOutcome
{
    Unknown,
    FactoryExecuted,
    HitOrCoalesced,
    Cancelled,
    Failed
}