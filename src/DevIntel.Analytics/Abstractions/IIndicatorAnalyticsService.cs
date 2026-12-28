using DevIntel.Analytics.Models;

namespace DevIntel.Analytics.Abstractions;

public interface IIndicatorAnalyticsService
{
    Task<GrowthAnalysisResult> CalculateGrowthAsync(
        GrowthAnalysisRequest request,
        CancellationToken cancellationToken = default);
}