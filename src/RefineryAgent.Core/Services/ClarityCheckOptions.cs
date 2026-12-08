using System.ComponentModel.DataAnnotations;

namespace RefineryAgent.Core.Services;

/// <summary>Settings from the "ClarityCheck" section of appsettings.json.</summary>
public sealed class ClarityCheckOptions
{
    public const string SectionName = "ClarityCheck";

    /// <summary>How many times to ask again when the answer fails validation. Keep it small: retries cost money.</summary>
    [Range(0, 3)]
    public int MaxRetries { get; set; } = 1;
}
