using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace DevIntel.Mcp.Server.Factory;

public static class McpToolResultFactory
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    public static CallToolResult CreateToolError(string message)
    {
        return new CallToolResult
        {
            IsError = true,
            Content =
            [
                new TextContentBlock
                {
                    Text = message
                }
            ]
        };
    }

    public static CallToolResult CreateToolSuccess<T>(T result)
    {
        return new CallToolResult
        {
            IsError = false,
            Content =
            [
                new TextContentBlock
                {
                    Text = JsonSerializer.Serialize(
                        result,
                        SerializerOptions)
                }
            ]
        };
    }
}