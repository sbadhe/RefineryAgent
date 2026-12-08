using System.ComponentModel.DataAnnotations;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>Settings from the "Prompts" section: where the prompt files are (relative to the app folder).</summary>
public sealed class PromptOptions
{
    public const string SectionName = "Prompts";

    [Required]
    public string ClaritySystemPromptFile { get; set; } = "Prompts/clarity-system-prompt.md";

    [Required]
    public string ClarityToolFile { get; set; } = "Prompts/report-clarity-issues.tool.json";
    
    [Required, MinLength(1)]
    public string[] DesignToolFiles { get; set; } =
    [
        "Prompts/search-architecture-docs.tool.json",
        "Prompts/read-architecture-doc.tool.json"
    ];
    
    [Required]
    public string DesignSystemPromptFile { get; set; } = "Prompts/design-system-prompt.md";
    
    [Required]
    public string DesignSubmitToolFile { get; set; } = "Prompts/submit-solution-design.tool.json";
}
