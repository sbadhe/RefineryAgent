using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;

namespace RefineryAgent.Core.Tests;

public class SolutionDesignValidatorTests
{
    private static readonly DesignContext Context = new(
        new Epic("PROJ-42", "REQ-1: Users can reset.\nREQ-2: Email is sent quickly.\nREQ-10: Admins see activity."),
        [new TrackedQuestion("Q1", "[Q1 - REQ-2]", "How fast?", true, ["Within 60 seconds."])]);

    private static readonly HashSet<string> DocumentsRead = new(StringComparer.OrdinalIgnoreCase) { "DOC:identity-service" };

    private readonly SolutionDesignValidator _validator = new();

    private static SolutionDesign Design(params string[] sources) => new(
        "PROJ-42", "Extend the Identity Service.", ["Identity Service - Extend"],
        [new DesignDecision("Use Identity Service", "Extend it.", "It owns passwords.", sources)],
        "sequenceDiagram\n  User->>Identity: reset", []);

    [Fact]
    public void Requirement_answer_and_read_document_are_valid_sources() =>
        Assert.Empty(_validator.Validate(Design("REQ-1", "[Q1 - REQ-2]", "DOC:identity-service"), Context, DocumentsRead));

    [Fact]
    public void Document_that_was_not_read_is_rejected() =>
        Assert.Contains("DOC:security-standard",
            Assert.Single(_validator.Validate(Design("DOC:security-standard"), Context, DocumentsRead)));

    [Fact]
    public void Requirement_not_in_the_epic_is_rejected() =>
        Assert.Single(_validator.Validate(Design("REQ-3"), Context, DocumentsRead));

    [Fact]
    public void Free_text_source_is_rejected() =>
        Assert.Single(_validator.Validate(Design("Q5 (partially)"), Context, DocumentsRead));

    [Fact]
    public void Decision_without_sources_is_rejected() =>
        Assert.Single(_validator.Validate(Design(), Context, DocumentsRead));
}