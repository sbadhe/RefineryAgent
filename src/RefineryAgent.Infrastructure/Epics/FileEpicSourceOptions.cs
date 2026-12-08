using System.ComponentModel.DataAnnotations;

namespace RefineryAgent.Infrastructure.Epics;

/// <summary>Settings from the "EpicSource" section.</summary>
public sealed class FileEpicSourceOptions
{
    public const string SectionName = "EpicSource";

    /// <summary>Folder with one file per epic: {EpicKey}.md. Relative to the app folder.</summary>
    [Required]
    public string Folder { get; set; } = "Samples";
}
