namespace RefineryAgent.Core.Models;

/// <summary>Where an epic stands after one run of the agent.</summary>
public enum RefinementStep
{
    /// <summary>Questions were just published (step 3).</summary>
    QuestionsPublished,

    /// <summary>The gate is closed: questions are still open (step 5).</summary>
    WaitingForAnswers,

    /// <summary>The gate is open: the epic may go to design (step 6, Lesson 4).</summary>
    ReadyForDesign
}

public sealed record RefinementOutcome(string EpicKey, RefinementStep Step, string Message);