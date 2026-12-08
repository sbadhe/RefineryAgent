using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RefineryAgent.Core;
using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;
using RefineryAgent.Infrastructure;
using RefineryAgent.Infrastructure.Claude;
using RefineryAgent.Core.Abstractions;
using System.Text.Json.Nodes;

// ---------------------------------------------------------------------------
// Composition root. Configuration sources, in order (later wins):
//   appsettings.json -> appsettings.{Environment}.json -> user-secrets -> environment variables -> command line
// ---------------------------------------------------------------------------
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory // find appsettings.json wherever you run from
});

builder.Configuration.AddUserSecrets<Program>(optional: true); // API keys and tokens live here locally
builder.Configuration.AddEnvironmentVariables();               // ...or in environment variables on a server
builder.Configuration.AddCommandLine(args);                    // --epic PROJ-42

builder.Services
    .AddRefineryAgentCore(builder.Configuration)
    .AddRefineryAgentInfrastructure(builder.Configuration);

using var host = builder.Build();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
var epicKey = host.Services.GetRequiredService<IConfiguration>()["epic"] ?? "PROJ-42";
// ---- Lesson 4 test: --search "words" or --read DOC:name -------------------------------
var config = host.Services.GetRequiredService<IConfiguration>();
if (config["search"] is not null || config["read"] is not null)
{
    using var testScope = host.Services.CreateScope();
    var knowledge = testScope.ServiceProvider.GetRequiredService<IArchitectureKnowledge>();

    if (config["search"] is { } query)
    {
        foreach (var hit in await knowledge.SearchAsync(query, 8))
            Console.WriteLine($"{hit.Id}  {hit.Title}\n    {hit.Snippet}\n");
    }
    else
    {
        var doc = await knowledge.GetAsync(config["read"]!);
        Console.WriteLine(doc is null ? "Not found." : $"{doc.Title} ({doc.Content.Length} chars)\n\n{doc.Content}");
    }
    return 0;
}
// ---- Lesson 4 test: --tool <name> --input '<json>' (exactly what Claude will send) -----
if (config["tool"] is { } toolName)
{
    using var toolScope = host.Services.CreateScope();
    var executor = toolScope.ServiceProvider.GetRequiredService<ArchitectureToolExecutor>();
    var input = JsonNode.Parse(config["input"] ?? "{}")!.AsObject();

    var outcome = await executor.ExecuteAsync(toolName, input);
    Console.WriteLine($"is_error: {outcome.IsError}\n{outcome.Content}");
    return 0;
}
// ---- Lesson 4 test: --design PROJ-42 (runs the agent loop and shows every tool call) ---
// ---- Lesson 4 test: --design PROJ-42 ----------------------------------------------------
if (config["design"] is { } designEpic)
{
    using var designScope = host.Services.CreateScope();
    var services = designScope.ServiceProvider;

    var epic = await services.GetRequiredService<IEpicSource>().GetEpicAsync(designEpic);
    var status = await services.GetRequiredService<IQuestionTracker>().GetStatusAsync(designEpic);
    var context = new DesignContext(epic, status.Questions.Where(QuestionStatus.IsAnswered).ToList());

    var result = await services.GetRequiredService<DesignAgent>().RunAsync(context);

    Console.WriteLine($"\n--- {result.Turns} turn(s) ---");
    foreach (var call in result.ToolCalls)
        Console.WriteLine($"turn {call.Turn}: {call.Tool} {call.Input}{(call.IsError ? "   [is_error]" : "")}");
    Console.WriteLine($"Documents read: {string.Join(", ", result.DocumentsRead)}");

    var designFolder = Path.Combine(AppContext.BaseDirectory, "data", "designs");
    Directory.CreateDirectory(designFolder);
    var designFile = Path.Combine(designFolder, $"{designEpic}.md");
    await File.WriteAllTextAsync(designFile, ToMarkdown(result.Design));
    Console.WriteLine($"Design saved to: {designFile}");

    var usage = host.Services.GetRequiredService<ClaudeUsageTracker>();
    Console.WriteLine($"Claude usage: {usage.Calls} call(s), {usage.InputTokens} input + {usage.OutputTokens} output tokens");
    return 0;
}

try
{
    using var scope = host.Services.CreateScope();
    var agent = scope.ServiceProvider.GetRequiredService<RefinementOrchestrator>();

    var outcome = await agent.ProcessAsync(epicKey);
    Console.WriteLine($"[{outcome.Step}] {outcome.EpicKey}: {outcome.Message}");
    return 0;
}
catch (OptionsValidationException ex)
{
    logger.LogError("Configuration error: {Message}", ex.Message);
    return 1;
}
catch (IntegrationException ex)
{
    // Structured error: the category tells us what to do next.
    logger.LogError("{System} error ({Category}, retryable: {Retryable}): {Message}",
        ex.SourceSystem, ex.Category, ex.IsRetryable, ex.Message);
    return ex.IsRetryable ? 3 : 1;
}
catch (ClarityCheckException ex)
{
    logger.LogError("{Message}\n{Errors}", ex.Message, string.Join('\n', ex.ValidationErrors));
    return 2;
}
catch (Exception ex)
{
    logger.LogError(ex, "Refinery Agent failed for {EpicKey}", epicKey);
    return 1;
}
finally
{
    var usage = host.Services.GetRequiredService<ClaudeUsageTracker>();
    //Console.WriteLine($"Claude usage this run: {usage.Calls} call(s), {usage.InputTokens} input + {usage.OutputTokens} output tokens");
}


static string ToMarkdown(SolutionDesign design)
{
    var md = new StringBuilder()
        .AppendLine($"# Solution design - {design.EpicKey}")
        .AppendLine().AppendLine("## Summary").AppendLine(design.Summary)
        .AppendLine().AppendLine("## Components");
    foreach (var component in design.Components) md.AppendLine($"- {component}");

    md.AppendLine().AppendLine("## Decisions");
    var number = 1;
    foreach (var decision in design.Decisions)
    {
        md.AppendLine()
            .AppendLine($"**D{number++} - {decision.Title}**  ")
            .AppendLine($"{decision.Decision}  ")
            .AppendLine($"*Why:* {decision.Rationale}  ")
            .AppendLine($"*Sources:* {string.Join(", ", decision.Sources)}");
    }

    md.AppendLine().AppendLine("## Diagram").AppendLine("```mermaid").AppendLine(design.MermaidDiagram).AppendLine("```")
        .AppendLine().AppendLine("## Risks and open points");
    foreach (var risk in design.Risks) md.AppendLine($"- {risk}");

    return md.ToString();
}