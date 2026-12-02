namespace DevIntel.Application.Models;

public sealed record Country(
    string Code,
    string Iso2Code,
    string Name,
    string Region,
    string IncomeLevel,
    string CapitalCity
);