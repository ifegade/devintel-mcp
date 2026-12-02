namespace DevIntel.Providers.WorldBank.Exception;

using System;


public sealed class WorldBankApiException : Exception
{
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
}