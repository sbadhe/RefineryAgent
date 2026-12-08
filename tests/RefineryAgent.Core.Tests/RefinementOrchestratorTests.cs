using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;

namespace RefineryAgent.Core.Tests;

/// <summary>Tests for THE GATE. No Claude, no Confluence: everything outside Core is a fake.</summary>
public class RefinementOrchestratorTests
{
    private static readonly Epic Epic = new("PROJ-42", "REQ-1: Users can reset.\nREQ-2: Email is sent quickly.");

    private static readonly ClarityIssue UnclearReq2 =
        new("REQ-2", "C1", "'quickly' has no number", "Within how many seconds must the email arrive?");

    [Fact]
    public async Task No_questions_yet_and_unclear_epic_publishes_questions()
    {
        var (orchestrator, analyzer, store) = Create(analyzerAnswer: [UnclearReq2], published: QuestionStatus.None);

        var outcome = await orchestrator.ProcessAsync("PROJ-42");

        Assert.Equal(RefinementStep.QuestionsPublished, outcome.Step);
        Assert.Equal(1, analyzer.Calls);
        Assert.Equal(1, store.PublishCalls);
    }

    [Fact]
    public async Task Clear_epic_goes_straight_to_design_without_publishing()
    {
        var (orchestrator, _, store) = Create(analyzerAnswer: [], published: QuestionStatus.None);

        var outcome = await orchestrator.ProcessAsync("PROJ-42");

        Assert.Equal(RefinementStep.ReadyForDesign, outcome.Step);
        Assert.Equal(0, store.PublishCalls);
    }

    [Fact]
    public async Task Gate_stays_closed_while_any_question_is_open_and_Claude_is_not_called()
    {
        var status = new QuestionStatus([Question("Q1", resolved: true), Question("Q2", resolved: false)]);
        var (orchestrator, analyzer, store) = Create(analyzerAnswer: [UnclearReq2], published: status);

        var outcome = await orchestrator.ProcessAsync("PROJ-42");

        Assert.Equal(RefinementStep.WaitingForAnswers, outcome.Step);
        Assert.Equal(0, analyzer.Calls);    // blocked runs cost nothing
        Assert.Equal(0, store.PublishCalls); // and never publish twice
    }

    [Fact]
    public async Task Gate_opens_when_all_questions_are_resolved()
    {
        var status = new QuestionStatus([Question("Q1", resolved: true), Question("Q2", resolved: true)]);
        var (orchestrator, _, _) = Create(analyzerAnswer: [], published: status);

        var outcome = await orchestrator.ProcessAsync("PROJ-42");

        Assert.Equal(RefinementStep.ReadyForDesign, outcome.Step);
    }

    // ---- helpers ------------------------------------------------------------------------

    private static TrackedQuestion Question(string id, bool resolved) =>
        new(id, $"[{id} - REQ-2]", "Within how many seconds?", resolved,
            resolved ? new[] { "Within 60 seconds." } : Array.Empty<string>());
    
    private static (RefinementOrchestrator, StubAnalyzer, StubQuestionStore) Create(
        IReadOnlyList<ClarityIssue> analyzerAnswer, QuestionStatus published)
    {
        var analyzer = new StubAnalyzer(analyzerAnswer);
        var store = new StubQuestionStore(published);

        var clarityCheck = new ClarityCheckService(
            new StubEpicSource(Epic),
            analyzer,
            new ClarityIssueValidator(),
            Options.Create(new ClarityCheckOptions()),
            NullLogger<ClarityCheckService>.Instance);

        var orchestrator = new RefinementOrchestrator(
            clarityCheck, store, store, NullLogger<RefinementOrchestrator>.Instance);

        return (orchestrator, analyzer, store);
    }

    // ---- fakes: tiny classes that replace the outside world -----------------------------

    private sealed class StubEpicSource(Epic epic) : IEpicSource
    {
        public Task<Epic> GetEpicAsync(string epicKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(epic);
    }

    /// <summary>Stands in for Claude. Counts how often it is called.</summary>
    private sealed class StubAnalyzer(IReadOnlyList<ClarityIssue> answer) : IClarityAnalyzer
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<ClarityIssue>> AnalyzeAsync(
            Epic epic, string? correctionFeedback = null, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(answer);
        }
    }

    /// <summary>Stands in for Confluence: returns a fixed status and counts publish calls.</summary>
    private sealed class StubQuestionStore(QuestionStatus status) : IQuestionPublisher, IQuestionTracker
    {
        public int PublishCalls { get; private set; }

        public Task<string> PublishAsync(ClarityResult result, CancellationToken cancellationToken = default)
        {
            PublishCalls++;
            return Task.FromResult("stub://questions");
        }

        public Task<QuestionStatus> GetStatusAsync(string epicKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(status);
    }
}