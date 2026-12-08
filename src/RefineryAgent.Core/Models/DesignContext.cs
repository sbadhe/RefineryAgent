namespace RefineryAgent.Core.Models;

/// <summary>
/// Everything the design step gets. Claude has no memory: if it isn't in here, the designer doesn't know it.
/// Only RESOLVED questions are passed - the gate guarantees there are no open ones.
/// </summary>
public sealed record DesignContext(Epic Epic, IReadOnlyList<TrackedQuestion> AnsweredQuestions);