using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>
/// Typed HttpClient for the Claude Messages API (Anthropic or Azure Foundry - see ClaudeOptions).
/// Base URL, headers, timeout and authentication are configured in DependencyInjection.cs.
/// </summary>
internal sealed class ClaudeMessagesClient(
    HttpClient http,
    IOptions<ClaudeOptions> options,
    ClaudeUsageTracker usage,
    ILogger<ClaudeMessagesClient> logger) : IClaudeMessagesClient
{
    public async Task<JsonObject> CreateMessageAsync(
        string systemPrompt,
        JsonArray messages,
        JsonArray? tools = null,
        JsonObject? toolChoice = null,
        int? maxTokens = null,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        
        var body = new JsonObject
        {
            ["model"] = settings.Model,
            ["max_tokens"] = maxTokens ?? settings.MaxTokens,
            ["system"] = systemPrompt,
            // DeepClone: a JSON node can only belong to one parent, and the caller keeps using its arrays.
            ["messages"] = messages.DeepClone()
        };
        if (tools is not null)
        {
            body["tools"] = tools.DeepClone();
        }
        if (toolChoice is not null)
        {
            body["tool_choice"] = toolChoice.DeepClone();
        }

        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync("v1/messages", content, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new ClaudeApiException(
                $"Claude API returned {(int)response.StatusCode} for {response.RequestMessage?.RequestUri}: {responseText}",
                (int)response.StatusCode);
        }

        var json = JsonNode.Parse(responseText)?.AsObject()
                   ?? throw new ClaudeApiException("Claude API returned an empty body.");

        var inputTokens = (int?)json["usage"]?["input_tokens"];
        var outputTokens = (int?)json["usage"]?["output_tokens"];
        usage.Record(inputTokens, outputTokens);

        logger.LogInformation(
            "Claude call finished: model={Model}, stop_reason={StopReason}, input_tokens={InputTokens}, output_tokens={OutputTokens}",
            settings.Model, (string?)json["stop_reason"], inputTokens, outputTokens);

        return json;
    }

    public async Task<JsonObject> ForceToolCallAsync(
        string systemPrompt,
        string userMessage,
        JsonNode toolDefinition,
        CancellationToken cancellationToken = default)
    {
        var toolName = (string?)toolDefinition["name"]
                       ?? throw new ArgumentException("Tool definition has no 'name'.", nameof(toolDefinition));

        var messages = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = userMessage });
        var tools = new JsonArray(toolDefinition.DeepClone());
        var choice = new JsonObject { ["type"] = "tool", ["name"] = toolName };

        var json = await CreateMessageAsync(systemPrompt, messages, tools, choice, cancellationToken: cancellationToken);
        if ((string?)json["stop_reason"] == "max_tokens")
        {
            throw new ClaudeApiException(
                $"Answer was cut off at max_tokens ({options.Value.MaxTokens}). Increase Claude:MaxTokens.");
        }

        var toolUse = json["content"]?.AsArray()
            .FirstOrDefault(block => (string?)block?["type"] == "tool_use" && (string?)block?["name"] == toolName);

        return toolUse?["input"]?.AsObject()
               ?? throw new ClaudeApiException($"Claude did not call the tool '{toolName}'.");
    }
}