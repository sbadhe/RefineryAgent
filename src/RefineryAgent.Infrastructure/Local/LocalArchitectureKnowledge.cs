using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Local;

/// <summary>"LocalArchitecture" section: a folder of markdown files acting as the team's architecture docs.</summary>
public sealed class LocalArchitectureOptions
{
    public const string SectionName = "LocalArchitecture";

    [Required]
    public string Folder { get; set; } = "ArchitectureDocs";

    /// <summary>Upper limit for one search, whatever Claude asks for.</summary>
    [Range(1, 25)]
    public int MaxSearchResults { get; set; } = 8;

    /// <summary>Longer docs are cut here, so one huge doc can't flood the context window.</summary>
    [Range(1000, 100000)]
    public int MaxDocumentChars { get; set; } = 15000;

    [Range(50, 1000)]
    public int SnippetChars { get; set; } = 300;
}

/// <summary>
/// Architecture knowledge from local .md files. Ids look like "DOC:identity-service" (the file name),
/// so they can be used directly as sources in design decisions.
/// </summary>
internal sealed partial class LocalArchitectureKnowledge(IOptions<LocalArchitectureOptions> options) : IArchitectureKnowledge
{
    private const string IdPrefix = "DOC:";

    public async Task<IReadOnlyList<ArchitectureSearchHit>> SearchAsync(
        string query, int maxResults, CancellationToken cancellationToken = default)
    {
        var terms = Terms(query);
        if (terms.Count == 0)
        {
            return [];
        }

        var scored = new List<(int Score, ArchitectureSearchHit Hit)>();

        foreach (var path in Directory.EnumerateFiles(Root, "*.md"))
        {
            var content = await File.ReadAllTextAsync(path, cancellationToken);
            var title = TitleOf(content, path);
            var lowerContent = content.ToLowerInvariant();
            var lowerTitle = title.ToLowerInvariant();

            // Simple relevance: a word in the title counts 3x, in the body 1x.
            var score = terms.Sum(term => Count(lowerContent, term) + 3 * Count(lowerTitle, term));
            if (score > 0)
            {
                var id = IdPrefix + Path.GetFileNameWithoutExtension(path);
                scored.Add((score, new ArchitectureSearchHit(id, title, Snippet(content, terms))));
            }
        }

        var limit = Math.Clamp(maxResults, 1, options.Value.MaxSearchResults);
        return scored
            .OrderByDescending(s => s.Score)
            .Take(limit)
            .Select(s => s.Hit)
            .ToList(); // an empty list is a valid answer: "nothing relevant found"
    }

    public async Task<ArchitectureDocument?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var name = id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase) ? id[IdPrefix.Length..] : id;

        // The id comes from Claude: untrusted input. Only plain names, so "../../secrets" can never be read.
        if (!SafeName().IsMatch(name))
        {
            return null;
        }

        var path = Path.Combine(Root, name + ".md");
        if (!File.Exists(path))
        {
            return null;
        }

        var content = await File.ReadAllTextAsync(path, cancellationToken);
        var title = TitleOf(content, path);

        var max = options.Value.MaxDocumentChars;
        if (content.Length > max)
        {
            content = content[..max] +
                      $"\n\n[... trimmed: the document has {content.Length} characters. Search for a more specific topic if you need the rest.]";
        }

        return new ArchitectureDocument(IdPrefix + name, title, content);
    }

    private string Root
    {
        get
        {
            var folder = options.Value.Folder;
            return Path.IsPathRooted(folder) ? folder : Path.Combine(AppContext.BaseDirectory, folder);
        }
    }

    private static List<string> Terms(string query) =>
        WordSplit().Split(query.ToLowerInvariant())
            .Where(term => term.Length > 2)
            .Distinct()
            .ToList();

    private static int Count(string text, string term)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(term, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += term.Length;
        }

        return count;
    }

    private static string TitleOf(string content, string path)
    {
        var heading = content.Split('\n').FirstOrDefault(line => line.StartsWith("# "));
        return heading is null ? Path.GetFileNameWithoutExtension(path) : heading[2..].Trim();
    }

    private string Snippet(string content, List<string> terms)
    {
        var lower = content.ToLowerInvariant();
        var first = terms.Select(term => lower.IndexOf(term, StringComparison.Ordinal))
                         .Where(index => index >= 0)
                         .DefaultIfEmpty(0)
                         .Min();

        var start = Math.Max(0, first - 80);
        var length = Math.Min(options.Value.SnippetChars, content.Length - start);
        var text = Whitespace().Replace(content.Substring(start, length), " ").Trim();
        return (start > 0 ? "..." : string.Empty) + text + "...";
    }

    [GeneratedRegex(@"^[a-z0-9-]+$", RegexOptions.IgnoreCase)]
    private static partial Regex SafeName();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex WordSplit();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}