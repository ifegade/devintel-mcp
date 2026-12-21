using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace DevIntel.Infrastructure.Caching;


public static class CacheKeys
{
    public static string Countries(string prefix)
        => $"{prefix}:countries";

    public static string Country(
        string prefix,
        string countryCode)
        => $"{prefix}:country:{Normalize(countryCode)}";

    public static string Indicators(string prefix)
        => $"{prefix}:indicators";

    public static string Indicator(
        string prefix,
        string indicatorCode)
        => $"{prefix}:indicator:{Normalize(indicatorCode)}";

    public static string Observations(
        string prefix,
        IReadOnlyCollection<string> countryCodes,
        string indicatorCode,
        int startYear,
        int endYear)
    {
        var normalizedCountries = countryCodes
            .Select(Normalize)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal);

        var countries = string.Join(
            ",",
            normalizedCountries);

        var canonicalRequest = string.Join(
            "|",
            countries,
            Normalize(indicatorCode),
            startYear.ToString(CultureInfo.InvariantCulture),
            endYear.ToString(CultureInfo.InvariantCulture));

        var hash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(canonicalRequest)));

        return $"{prefix}:observations:{hash}";
    }

    private static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.Trim().ToUpperInvariant();
    }
}
