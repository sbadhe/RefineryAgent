using System.Text.RegularExpressions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Services;

/// <summary>
/// Checks the MEANING of a submitted design. The tool schema guarantees the shape (a list of sources);
/// only code can check that each source is real: a requirement in the epic, an answered question,
/// or a document the agent actually READ in this run.
/// </summary>
public sealed partial class SolutionDesignValidator
{
    public const int MaxDecisions = 8;

    public IReadOnlyList<string> Validate(SolutionDesign design, DesignContext context, IReadOnlySet<string> documentsRead)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(design.Summary))
        {
            errors.Add("The summary is empty.");
        }

        if (design.Decisions.Count == 0)
        {
            errors.Add("There are no decisions.");
        }

        if (design.Decisions.Count > MaxDecisions)
        {
            errors.Add($"There are {design.Decisions.Count} decisions; the maximum is {MaxDecisions}. Merge or drop the least important.");
        }

        if (string.IsNullOrWhiteSpace(design.MermaidDiagram))
        {
            errors.Add("The mermaid_diagram is empty.");
        }

        var labels = context.AnsweredQuestions.Select(q => q.Label).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var exampleLabel = labels.FirstOrDefault() ?? "[Q1 - REQ-1]";

        foreach (var decision in design.Decisions)
        {
            if (decision.Sources.Count == 0)
            {
                errors.Add($"Decision '{decision.Title}' has no sources.");
                continue;
            }

            foreach (var source in decision.Sources)
            {
                if (!IsValidSource(source.Trim(), context, labels, documentsRead))
                {
                    errors.Add(
                        $"Decision '{decision.Title}': source '{source}' is not valid. Use a requirement id from the epic (REQ-n), " +
                        $"an exact question label (e.g. {exampleLabel}), or the DOC: id of a document you READ in this run.");
                }
            }
        }

        return errors;
    }

    private static bool IsValidSource(
        string source, DesignContext context, HashSet<string> labels, IReadOnlySet<string> documentsRead)
    {
        if (RequirementId().IsMatch(source))
        {
            // Whole-word match, so "REQ-1" does not match inside "REQ-10".
            return Regex.IsMatch(context.Epic.Content, $@"\b{Regex.Escape(source)}\b", RegexOptions.IgnoreCase);
        }

        if (source.StartsWith("DOC:", StringComparison.OrdinalIgnoreCase))
        {
            return documentsRead.Contains(source); // seen in a search is not enough: it must have been READ
        }

        return labels.Contains(source);
    }

    [GeneratedRegex(@"^REQ-\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex RequirementId();
}