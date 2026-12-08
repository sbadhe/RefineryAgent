# Refinery Agent — study project (Claude Certified Architect prep)

An agent that refines epics. The pipeline so far:

1. Read an epic, ask Claude which requirements are unclear, validate the answer in code, retry once,
   and publish the questions.
2. **The gate** — wait (idempotently, re-run any time) until every question is resolved before moving on.
3. Once clear/resolved, run a tool-using Claude agent (`DesignAgent`) that searches and reads internal
   architecture docs and produces a validated solution design (summary, components, decisions with
   cited sources, a Mermaid diagram, risks).

## Structure

```
RefineryAgent.slnx
├─ Directory.Build.props          shared settings (net10.0, nullable, implicit usings)
├─ Directory.Packages.props       all NuGet versions in one place
├─ src/
│  ├─ RefineryAgent.Core/          business rules — no Claude, no HTTP, no files
│  │  ├─ Models/                  Epic, ClarityIssue, ClarityResult, DesignContext, SolutionDesign, ...
│  │  ├─ Abstractions/            IEpicSource, IClarityAnalyzer, IQuestionPublisher, IQuestionTracker,
│  │  │                           IArchitectureKnowledge, ISolutionDesigner  (ports)
│  │  └─ Services/                RefinementOrchestrator (pipeline + gate), ClarityCheckService
│  │                              (flow + retry), ClarityIssueValidator, SolutionDesignValidator, options
│  ├─ RefineryAgent.Infrastructure/  the outside world
│  │  ├─ Claude/                  typed HttpClient for /v1/messages, auth (API key or Entra ID),
│  │  │                           ClarityAnalyzer, DesignAgent (tool-use loop), ArchitectureToolExecutor,
│  │  │                           PromptLibrary, ClaudeUsageTracker
│  │  ├─ Prompts/                 system prompts (.md) + tool schemas (.json) — edit these, not C#
│  │  ├─ Epics/                   FileEpicSource (a later lesson swaps in a Jira-backed source)
│  │  └─ Local/                   LocalQuestionStore, LocalArchitectureKnowledge — file-backed
│  │                              placeholders a later lesson replaces with real backends
│  └─ RefineryAgent.Cli/           composition root: config + DI + run
│     ├─ appsettings.json
│     ├─ Samples/PROJ-42.md
│     └─ ArchitectureDocs/        sample architecture corpus for the design agent
└─ tests/
   ├─ RefineryAgent.Core.Tests/    unit tests with fakes — no API key needed
   └─ SolutionDesignValidatorTests.cs  (linked into the test project via its .csproj)
```

Dependencies point inward: `Cli → Infrastructure → Core`. Core never references Infrastructure.

## Run

```bash
# 1. API key — never in appsettings.json or git (only needed when Claude:Auth = ApiKey)
cd src/RefineryAgent.Cli
dotnet user-secrets set "Claude:ApiKey" "sk-ant-..."
#    (or on a server: environment variable Claude__ApiKey)

# 2. Run (from the solution folder)
cd ../..
dotnet run --project src/RefineryAgent.Cli
dotnet run --project src/RefineryAgent.Cli -- --epic PROJ-42

# 3. Tests (no API key, no cost)
dotnet test
```

Extra flags on the CLI, for testing individual pieces:

| Flag                            | What it does                                                        |
|----------------------------------|----------------------------------------------------------------------|
| `--search "words"`               | Query `IArchitectureKnowledge` directly                              |
| `--read DOC:name`                | Read one architecture doc directly                                   |
| `--tool <name> --input '<json>'` | Call `ArchitectureToolExecutor` with a raw tool payload, as Claude would send it |
| `--design PROJ-42`               | Run `DesignAgent` end to end, print every tool call, write `data/designs/{epic}.md` |

Exit codes for the normal run: `0` success, `1` technical/config error, `2` clarity answer still
invalid after retries (needs a human), `3` retryable integration error.

## Where to change what

| I want to…                              | Change                                                           |
|------------------------------------------|-------------------------------------------------------------------|
| Use another model / token limit          | `appsettings.json` → `Claude`                                    |
| Switch provider or auth (Anthropic/Foundry, API key/Entra ID) | `appsettings.json` → `Claude:Provider` / `Claude:Auth` |
| Change the clarity criteria              | `Infrastructure/Prompts/clarity-system-prompt.md`                 |
| Change the clarity JSON shape            | `Prompts/report-clarity-issues.tool.json` + DTOs + `ClarityIssue` |
| Allow more clarity retries               | `appsettings.json` → `ClarityCheck:MaxRetries`                    |
| Change what the design agent considers   | `Infrastructure/Prompts/design-system-prompt.md`                  |
| Change the design JSON shape             | `Prompts/submit-solution-design.tool.json` + DTOs + `SolutionDesign` |
| Add/change architecture tools            | `ArchitectureToolExecutor` + matching `.tool.json` schema          |
| Tune the design agent loop               | `appsettings.json` → `DesignAgent:MaxTurns` / `MaxTokens` / `MaxSubmitAttempts` |
| Read epics from Jira                     | New `IEpicSource` in Infrastructure, swap in `DependencyInjection.cs` |
| Read architecture docs from Confluence   | New `IArchitectureKnowledge` in Infrastructure, swap in `DependencyInjection.cs` |
