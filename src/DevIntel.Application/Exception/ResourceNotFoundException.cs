namespace DevIntel.Application.Exception;

public sealed class ResourceNotFoundException(
    string resourceType,
    string resourceIdentifier)
    : System.Exception(
        $"{resourceType} '{resourceIdentifier}' was not found.")
{
    public string ResourceType { get; } = resourceType;

    public string ResourceIdentifier { get; } =
        resourceIdentifier;
}