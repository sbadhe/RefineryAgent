using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>ISolutionDesigner (Core) implemented by the Claude design agent. Step 6 plugs this into the gate.</summary>
internal sealed class ClaudeSolutionDesigner(DesignAgent agent) : ISolutionDesigner
{
    public async Task<SolutionDesign> DesignAsync(DesignContext context, CancellationToken cancellationToken = default) =>
        (await agent.RunAsync(context, cancellationToken)).Design;
}