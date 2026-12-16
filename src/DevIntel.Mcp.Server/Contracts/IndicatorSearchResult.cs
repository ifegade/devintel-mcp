namespace DevIntel.Mcp.Server.Contracts;

public sealed record IndicatorSearchResult(
    string Code,
    string Name,
    string Unit,
    string SourceName
);