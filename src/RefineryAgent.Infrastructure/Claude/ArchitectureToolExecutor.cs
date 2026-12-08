using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>What goes back to Claude as a tool_result.</summary>
/// <param name="Content">Text Claude reads.</param>
/// <param name="IsError">True when the call failed in a way Claude should react to (bad id, missing input, outage).</param>
public sealed record ToolOutcome(string Content, bool IsError);

/// <summary>
/// The tool execution layer: Claude ASKS for a tool, this code DOES it.
/// Every failure becomes a tool_result Claude can act on - the agent never crashes on a bad tool call.
/// (Step 7 adds guards here: the "hook" layer.)
/// </summary>
public sealed class ArchitectureToolExecutor(
    IArchitectureKnowledge knowledge,
    ILogger<ArchitectureToolExecutor> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<ToolOutcome> ExecuteAsync(string toolName, JsonObject input, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Tool call: {Tool} {Input}", toolName, input.ToJsonString());

        try
        {
            return toolName switch
            {
                "search_architecture_docs" => await SearchAsync(input, cancellationToken),
                "read_architecture_doc" => await ReadAsync(input, cancellationToken),
                _ => new ToolOutcome(
                    $"Unknown tool '{toolName}'. Available tools: search_architecture_docs, read_architecture_doc.", IsError: true)
            };
        }
        catch (IntegrationException ex)
        {
            // Structured error back to Claude: what kind of failure, and whether trying again makes sense.
            var error = new { error = ex.Category.ToString(), retryable = ex.IsRetryable, message = ex.Message };
            return new ToolOutcome(JsonSerializer.Serialize(error, Json), IsError: true);
        }
    }

    private async Task<ToolOutcome> SearchAsync(JsonObject input, CancellationToken cancellationToken)
    {
        var query = (string?)input["query"];
        if (string.IsNullOrWhiteSpace(query))
        {
            return new ToolOutcome("The 'query' input is required: give 2 to 6 keywords.", IsError: true);
        }

        var maxResults = (int?)input["max_results"] ?? 8;
        var hits = await knowledge.SearchAsync(query, maxResults, cancellationToken);

        if (hits.Count == 0)
        {
            // NOT an error: a valid answer. Tell Claude what to do next.
            return new ToolOutcome($"No documents matched '{query}'. Try different or broader keywords.", IsError: false);
        }

        return new ToolOutcome(JsonSerializer.Serialize(hits, Json), IsError: false);
    }

    private async Task<ToolOutcome> ReadAsync(JsonObject input, CancellationToken cancellationToken)
    {
        var id = (string?)input["id"];
        if (string.IsNullOrWhiteSpace(id))
        {
            return new ToolOutcome("The 'id' input is required, e.g. DOC:identity-service.", IsError: true);
        }

        var document = await knowledge.GetAsync(id, cancellationToken);
        if (document is null)
        {
            return new ToolOutcome(
                $"No document with id '{id}'. Use ids from search_architecture_docs results or 'See DOC:...' links.", IsError: true);
        }

        return new ToolOutcome($"# {document.Title} ({document.Id})\n\n{document.Content}", IsError: false);
    }
}