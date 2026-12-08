using Microsoft.Extensions.Logging;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Services;

/// <summary>
/// Runs the pipeline for one epic, from wherever it stands now. Safe to run again and again
/// (from a schedule or a webhook): every run reads the current state first.
///
///   no questions yet  -> step 2 clarity check -> step 3 publish questions (or straight to design if clear)
///   questions open    -> THE GATE stays closed (no Claude call, no cost)
///   all resolved      -> THE GATE opens -> ready for design (Lesson 4)
/// </summary>
public sealed class RefinementOrchestrator(
    ClarityCheckService clarityCheck,
    IQuestionPublisher publisher,
    IQuestionTracker tracker,
    ILogger<RefinementOrchestrator> logger)
{
    public async Task<RefinementOutcome> ProcessAsync(string epicKey, CancellationToken cancellationToken = default)
    {
        var status = await tracker.GetStatusAsync(epicKey, cancellationToken);

        if (status.Total == 0)
        {
            var result = await clarityCheck.CheckAsync(epicKey, cancellationToken);
            if (result.IsClear)
            {
                return new RefinementOutcome(epicKey, RefinementStep.ReadyForDesign,
                    "Epic is clear, no questions needed.");
            }

            var location = await publisher.PublishAsync(result, cancellationToken);
            return new RefinementOutcome(epicKey, RefinementStep.QuestionsPublished,
                $"{result.Issues.Count} question(s) published: {location}");
        }

        // ---- THE GATE (step 5): a rule in code, not in a prompt --------------------------
        if (!status.AllResolved)
        {
            logger.LogInformation("{EpicKey}: {Open} of {Total} question(s) still open - design blocked",
                epicKey, status.Open, status.Total);

            return new RefinementOutcome(epicKey, RefinementStep.WaitingForAnswers,
                $"{status.Open} of {status.Total} question(s) still open.");
        }

        logger.LogInformation("{EpicKey}: all {Total} question(s) resolved - gate open", epicKey, status.Total);
        return new RefinementOutcome(epicKey, RefinementStep.WaitingForAnswers,
            $"{status.Open} of {status.Total} question(s) still open ({status.ResolvedWithoutAnswer} resolved without an answer).");
    }
}