namespace RefineryAgent.Core.Models;

/// <summary>Facts about the published questions of one epic. The RULE using these facts lives in RefinementOrchestrator.</summary>
public sealed record QuestionStatus(IReadOnlyList<TrackedQuestion> Questions)
{
    /// <summary>No questions were published for this epic (yet).</summary>
    public static QuestionStatus None { get; } = new([]);

    public int Total => Questions.Count;

    /// <summary>Open = not resolved, OR resolved without any real answer. A ticked box alone is not an answer.</summary>
    public int Open => Questions.Count(q => !IsAnswered(q));

    public int ResolvedWithoutAnswer => Questions.Count(q => q.IsResolved && !HasAnswer(q));

    public bool AllResolved => Total > 0 && Open == 0;

    public static bool IsAnswered(TrackedQuestion question) => question.IsResolved && HasAnswer(question);

    private static bool HasAnswer(TrackedQuestion question) =>
        question.Answers.Any(answer => !string.IsNullOrWhiteSpace(answer));
}