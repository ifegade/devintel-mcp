using DevIntel.Application.Models;

namespace DevIntel.Application.Absractions;

public interface IDevelopmentDataProvider
{
    Task<IReadOnlyList<Country>> GetCountriesAsync(
        CancellationToken cancellationToken = default);

    Task<Country?> GetCountryAsync(
        string countryCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EconomicIndicator>> GetIndicatorsAsync(
        CancellationToken cancellationToken = default);

    Task<EconomicIndicator?> GetIndicatorAsync(
        string indicatorCode,
        CancellationToken cancellationToken = default);

    Task<IndicatorSeries> GetObservationsAsync(
        IReadOnlyCollection<string> countryCodes,
        string indicatorCode,
        int startYear,
        int endYear,
        CancellationToken cancellationToken = default);
}