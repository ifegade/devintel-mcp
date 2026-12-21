namespace DevIntel.Providers.WorldBank.Exception;

using System;


public sealed class WorldBankApiException : Exception
{
    
    public string ErrorCode { get; }

    public string ErrorKey { get; }
    public WorldBankApiException(string message)
        : base(message)
    {
    }

    public WorldBankApiException(
        string message,
        System.Exception innerException)
        : base(message, innerException)
    {
    }

    public WorldBankApiException(
        string errorCode,
        string errorKey,
        string message)
        : base(message)
    {
        ErrorCode = errorCode;
        ErrorKey = errorKey;
    }
}
