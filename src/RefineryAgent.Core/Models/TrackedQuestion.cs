namespace RefineryAgent.Core.Models;

/// <summary>A question the agent published, as it stands now in Confluence (or the local store).</summary>
/// <param name="Id">The comment id (Confluence) or Q1, Q2... (local store).</param>
/// <param name="Label">Stable label that links the question to its requirement, e.g. "[Q1 - REQ-2]".</param>
/// <param name="Question">The question text.</param>
/// <param name="IsResolved">True once someone resolved the comment.</param>
/// <param name="Answers">Replies to the question. Used by the design step (Lesson 4).</param>
public sealed record TrackedQuestion(
    string Id,
    string Label,
    string Question,
    bool IsResolved,
    IReadOnlyList<string> Answers);