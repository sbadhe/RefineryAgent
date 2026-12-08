using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>Step 6: produce a solution design. The implementation (a Claude agent) lives in Infrastructure.</summary>
public interface ISolutionDesigner
{
    Task<SolutionDesign> DesignAsync(DesignContext context, CancellationToken cancellationToken = default);
}