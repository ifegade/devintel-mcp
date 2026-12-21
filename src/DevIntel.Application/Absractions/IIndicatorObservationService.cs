using DevIntel.Application.Models;

namespace DevIntel.Application.Absractions;

public interface IIndicatorObservationService
{
    Task<IndicatorObservationResult> GetObservationsAsync(
        IndicatorObservationRequest request,
        CancellationToken cancellationToken = default);
}