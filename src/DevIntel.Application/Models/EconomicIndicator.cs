namespace DevIntel.Application.Models;

public sealed record EconomicIndicator(
    string Code,
    string Name,
    string Unit,
    string Description,
    string SourceId,
    string SourceName,
    string SourceOrganization
);