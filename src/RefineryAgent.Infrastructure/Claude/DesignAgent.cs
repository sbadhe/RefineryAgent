using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>"DesignAgent" section.</summary>
public sealed class DesignAgentOptions
{
    public const string SectionName = "DesignAgent";

    /// <summary>Safety net, NOT the normal way to stop. The last turn forces the submit tool.</summary>
    [Range(2, 30)]
    public int MaxTurns { get; set; } = 12;

    /// <summary>Output budget per call for the design agent. The clarity check keeps Claude:MaxTokens.</summary>
    [Range(1024, 64000)]
    public int MaxTokens { get; set; } = 12000;

    /// <summary>How many times a rejected design may be resubmitted before a human takes over.</summary>
    [Range(1, 3)]
    public int MaxSubmitAttempts { get; set; } = 2;
}

/// <summary>One tool call the agent made - for logging, tests and explaining what it did.</summary>
public sealed record AgentToolCall(int Turn, string Tool, string Input, bool IsError);

/// <summary>Everything a run produced.</summary>
public sealed record DesignAgentResult(
    SolutionDesign Design,
    JsonArray Messages,
    IReadOnlyList<AgentToolCall> ToolCalls,
    int Turns,
    IReadOnlyCollection<string> DocumentsRead);

/// <summary>The loop hit MaxTurns without a valid design: stop and let a human look, never loop forever.</summary>
public sealed class DesignAgentLimitException(string message, IReadOnlyList<AgentToolCall> toolCalls) : Exception(message)
{
    public IReadOnlyList<AgentToolCall> ToolCalls { get; } = toolCalls;
}

/// <summary>The design kept failing validation after MaxSubmitAttempts: a human must review it.</summary>
public sealed class SolutionDesignRejectedException(string message, IReadOnlyList<string> errors) : Exception(message)
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

/// <summary>
/// THE AGENT LOOP. Claude researches with the architecture tools, then ends by calling submit_solution_design.
/// The submission is validated in code; a rejection goes back as an is_error tool_result so Claude can fix it.
/// </summary>
public sealed class DesignAgent(
    IClaudeMessagesClient claude,
    PromptLibrary prompts,
    ArchitectureToolExecutor tools,
    SolutionDesignValidator validator,
    IOptions<DesignAgentOptions> options,
    ILogger<DesignAgent> logger)
{
    private const string SubmitTool = "submit_solution_design";
    private const string ReadTool = "read_architecture_doc";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public async Task<DesignAgentResult> RunAsync(DesignContext context, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var messages = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = BuildBrief(context) });
        var allTools = new JsonArray(prompts.DesignTools
            .Select(tool => tool?.DeepClone())
            .Append(prompts.DesignSubmitTool.DeepClone())
            .ToArray());
        var forceSubmit = new JsonObject { ["type"] = "tool", ["name"] = SubmitTool };

        var toolCalls = new List<AgentToolCall>();
        var documentsRead = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var submitAttempts = 0;
        var mustSubmit = false;

        for (var turn = 1; turn <= settings.MaxTurns; turn++)
        {
            // Last turn of the budget, or Claude stopped without submitting: FORCE the final tool.
            var choice = mustSubmit || turn == settings.MaxTurns ? forceSubmit : null;

            var response = await claude.CreateMessageAsync(
                prompts.DesignSystemPrompt, messages, allTools,
                toolChoice: choice,
                maxTokens: settings.MaxTokens,
                cancellationToken: cancellationToken);

            var content = response["content"]?.AsArray() ?? new JsonArray();
            var stopReason = (string?)response["stop_reason"] ?? "unknown";
            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = content.DeepClone() });

            if (stopReason == "max_tokens")
            {
                throw new ClaudeApiException(
                    $"The design answer was cut off at {settings.MaxTokens} tokens. Increase DesignAgent:MaxTokens.");
            }

            if (stopReason != "tool_use")
            {
                // Claude wrote text instead of calling the tool: ask once more, and force the tool next turn.
                messages.Add(new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = $"Submit your design now by calling {SubmitTool}."
                });
                mustSubmit = true;
                continue;
            }

            var results = new JsonArray();
            foreach (var block in content.Where(b => (string?)b?["type"] == "tool_use"))
            {
                var toolUseId = (string?)block?["id"] ?? string.Empty;
                var toolName = (string?)block?["name"] ?? string.Empty;
                var input = block?["input"]?.AsObject() ?? new JsonObject();

                if (toolName == SubmitTool)
                {
                    submitAttempts++;
                    var (design, errors) = CheckSubmission(input, context, documentsRead);
                    toolCalls.Add(new AgentToolCall(turn, toolName, $"{design?.Decisions.Count ?? 0} decision(s)", errors.Count > 0));

                    if (design is not null && errors.Count == 0)
                    {
                        logger.LogInformation("Design accepted after {Turns} turn(s), {Attempts} submission(s)", turn, submitAttempts);
                        return new DesignAgentResult(design, messages, toolCalls, turn, documentsRead);
                    }

                    logger.LogWarning("Design rejected (attempt {Attempt}): {Errors}", submitAttempts, string.Join(" | ", errors));

                    if (submitAttempts >= settings.MaxSubmitAttempts)
                    {
                        throw new SolutionDesignRejectedException(
                            $"Design for {context.Epic.Key} still invalid after {submitAttempts} submission(s). A human must review it.",
                            errors);
                    }

                    // Specific feedback, as an error result: Claude may read a missing doc, or fix the sources.
                    results.Add(ToolResult(toolUseId,
                        "Design rejected. Fix ONLY these problems, then call submit_solution_design again:\n- " +
                        string.Join("\n- ", errors),
                        isError: true));
                    continue;
                }

                var outcome = await tools.ExecuteAsync(toolName, input, cancellationToken);
                toolCalls.Add(new AgentToolCall(turn, toolName, input.ToJsonString(), outcome.IsError));

                // Remember what was really READ: only these documents may be cited as sources.
                if (toolName == ReadTool && !outcome.IsError && (string?)input["id"] is { } docId)
                {
                    documentsRead.Add(docId.StartsWith("DOC:", StringComparison.OrdinalIgnoreCase) ? docId.Trim() : "DOC:" + docId.Trim());
                }

                results.Add(ToolResult(toolUseId, outcome.Content, outcome.IsError));
            }

            messages.Add(new JsonObject { ["role"] = "user", ["content"] = results });
        }

        throw new DesignAgentLimitException(
            $"Design agent did not produce a valid design within {settings.MaxTurns} turns. A human should review the epic.",
            toolCalls);
    }

    private (SolutionDesign? Design, IReadOnlyList<string> Errors) CheckSubmission(
        JsonObject input, DesignContext context, IReadOnlySet<string> documentsRead)
    {
        try
        {
            var design = ToDesign(input, context.Epic.Key);
            return (design, validator.Validate(design, context, documentsRead));
        }
        catch (JsonException ex)
        {
            return (null, [$"The input does not match the tool schema: {ex.Message}"]);
        }
    }

    private static SolutionDesign ToDesign(JsonObject input, string epicKey)
    {
        var dto = input.Deserialize<SubmitDesignDto>(Json) ?? new SubmitDesignDto(null, null, null, null, null);

        return new SolutionDesign(
            epicKey,
            dto.Summary ?? string.Empty,
            dto.Components ?? [],
            (dto.Decisions ?? [])
                .Select(d => new DesignDecision(
                    d.Title ?? "(untitled)",
                    d.Decision ?? string.Empty,
                    d.Rationale ?? string.Empty,
                    (d.Sources ?? []).Select(s => s.Trim()).ToList()))
                .ToList(),
            StripFences(dto.MermaidDiagram ?? string.Empty),
            dto.Risks ?? []);
    }

    private static string StripFences(string diagram)
    {
        var text = diagram.Trim();
        if (text.StartsWith("```"))
        {
            var firstNewline = text.IndexOf('\n');
            text = firstNewline >= 0 ? text[(firstNewline + 1)..] : string.Empty;
        }

        if (text.EndsWith("```"))
        {
            text = text[..^3];
        }

        return text.Trim();
    }

    private static JsonObject ToolResult(string toolUseId, string content, bool isError) => new()
    {
        ["type"] = "tool_result",
        ["tool_use_id"] = toolUseId,
        ["content"] = content,
        ["is_error"] = isError
    };

    private static string BuildBrief(DesignContext context)
    {
        var brief = new StringBuilder()
            .AppendLine($"Design the solution for epic {context.Epic.Key}.")
            .AppendLine()
            .AppendLine("## Epic")
            .AppendLine(context.Epic.Content)
            .AppendLine()
            .AppendLine("## Product owner answers (decisions - follow them; cite them by their exact label)");

        if (context.AnsweredQuestions.Count == 0)
        {
            brief.AppendLine("(none - the epic was clear)");
        }

        foreach (var question in context.AnsweredQuestions)
        {
            brief.AppendLine($"{question.Label} {question.Question}");
            foreach (var answer in question.Answers)
            {
                brief.AppendLine($"  Answer: {answer}");
            }
        }

        return brief.ToString();
    }
}

// Wire format of submit_solution_design. Nullable on purpose: a missing field becomes a validation error, not a crash.
internal sealed record SubmitDesignDto(
    string? Summary, List<string>? Components, List<DecisionDto>? Decisions, string? MermaidDiagram, List<string>? Risks);

internal sealed record DecisionDto(string? Title, string? Decision, string? Rationale, List<string>? Sources);