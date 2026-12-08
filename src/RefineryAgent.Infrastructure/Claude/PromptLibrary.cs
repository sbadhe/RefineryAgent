using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>Loads the prompt files once at startup (registered as a singleton).</summary>
public sealed class PromptLibrary
{
    public PromptLibrary(IOptions<PromptOptions> options)
    {
        var settings = options.Value;
        ClaritySystemPrompt = File.ReadAllText(Resolve(settings.ClaritySystemPromptFile));
        ClarityTool = JsonNode.Parse(File.ReadAllText(Resolve(settings.ClarityToolFile)))
                      ?? throw new InvalidOperationException($"Tool file '{settings.ClarityToolFile}' is empty.");
        DesignTools = new JsonArray(settings.DesignToolFiles
            .Select(file => JsonNode.Parse(File.ReadAllText(Resolve(file))))
            .ToArray());
        DesignSystemPrompt = File.ReadAllText(Resolve(settings.DesignSystemPromptFile));
        
        DesignSubmitTool = JsonNode.Parse(File.ReadAllText(Resolve(settings.DesignSubmitToolFile)))
                           ?? throw new InvalidOperationException($"Tool file '{settings.DesignSubmitToolFile}' is empty.");
    }

    public string ClaritySystemPrompt { get; }

    public JsonNode ClarityTool { get; }
    
    public JsonArray DesignTools { get; }
    
    public string DesignSystemPrompt { get; }
    
    public JsonNode DesignSubmitTool { get; }

    private static string Resolve(string path)
    {
        var fullPath = Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
        return File.Exists(fullPath)
            ? fullPath
            : throw new FileNotFoundException($"Prompt file not found: {fullPath}", fullPath);
    }
}
