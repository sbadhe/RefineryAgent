using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;

namespace RefineryAgent.Core.Tests;

public class ClarityIssueValidatorTests
{
    private static readonly Epic Epic = new("PROJ-42", "REQ-1: Users can reset.\nREQ-2: Email is sent quickly.");
    private readonly ClarityIssueValidator _validator = new();

    [Fact]
    public void Valid_issue_has_no_errors()
    {
        var issues = new[] { new ClarityIssue("REQ-2", "C1", "'quickly' has no number", "Within how many seconds?") };

        Assert.Empty(_validator.Validate(issues, Epic));
    }

    [Fact]
    public void Unknown_requirement_is_rejected()
    {
        var issues = new[] { new ClarityIssue("REQ-99", "C1", "x", "What?") };

        Assert.Contains(_validator.Validate(issues, Epic), e => e.Contains("REQ-99"));
    }

    [Fact]
    public void Question_without_question_mark_is_rejected()
    {
        var issues = new[] { new ClarityIssue("REQ-1", "C4", "x", "Please clarify errors") };

        Assert.Single(_validator.Validate(issues, Epic));
    }

    [Fact]
    public void Unknown_criterion_is_rejected()
    {
        var issues = new[] { new ClarityIssue("REQ-1", "C9", "x", "What?") };

        Assert.Single(_validator.Validate(issues, Epic));
    }
}
