using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Infrastructure.Epics;

/// <summary>Reads epics from local files. Lesson 3 replaces this with a Jira source - same interface.</summary>
internal sealed class FileEpicSource(IOptions<FileEpicSourceOptions> options) : IEpicSource
{
    public async Task<Epic> GetEpicAsync(string epicKey, CancellationToken cancellationToken = default)
    {
        var folder = options.Value.Folder;
        var root = Path.IsPathRooted(folder) ? folder : Path.Combine(AppContext.BaseDirectory, folder);
        var path = Path.Combine(root, $"{epicKey}.md");

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"No sample file for epic {epicKey}: {path}", path);
        }

        var content = await File.ReadAllTextAsync(path, cancellationToken);
        return new Epic(epicKey, content);
    }
}
