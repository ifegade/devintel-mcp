namespace DevIntel.Application.Exception;

public sealed class InvalidIndicatorException : System.Exception
{
    public string IndicatorCode { get; }

    public InvalidIndicatorException(string indicatorCode)
        : base($"Indicator '{indicatorCode}' does not exist.")
    {
        IndicatorCode = indicatorCode;
    }
}