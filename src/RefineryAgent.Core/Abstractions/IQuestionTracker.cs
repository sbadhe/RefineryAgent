using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>Steps 4-5: read the CURRENT state of the published questions. Reports facts only; never decides.</summary>
public interface IQuestionTracker
{
    Task<QuestionStatus> GetStatusAsync(string epicKey, CancellationToken cancellationToken = default);
}