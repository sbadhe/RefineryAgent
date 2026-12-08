using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>
/// Where epics come from. Today: a sample file. Lesson 3: Jira.
/// Core depends on this interface only, so swapping the source changes no business code.
/// </summary>
public interface IEpicSource
{
    Task<Epic> GetEpicAsync(string epicKey, CancellationToken cancellationToken = default);
}
