using System.Text.Json.Nodes;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>Thin wrapper around POST /v1/messages. Knows HTTP and JSON, nothing about epics.</summary>
public interface IClaudeMessagesClient
{
    /// <summary>
    /// One call with the full conversation so far. Returns Claude's whole response
    /// (content blocks, stop_reason, usage). The caller decides what happens next.
    /// </summary>
    Task<JsonObject> CreateMessageAsync(
        string systemPrompt,
        JsonArray messages,
        JsonArray? tools = null,
        JsonObject? toolChoice = null,
        int? maxTokens = null,
        CancellationToken cancellationToken = default);

    /// <summary>One message, Claude FORCED to answer through the given tool. Returns the tool's input.</summary>
    Task<JsonObject> ForceToolCallAsync(
        string systemPrompt,
        string userMessage,
        JsonNode toolDefinition,
        CancellationToken cancellationToken = default);
}