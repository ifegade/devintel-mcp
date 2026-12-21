namespace DevIntel.Application.Exception;

public sealed class DataIntegrityException(string message)
    : System.Exception(message);