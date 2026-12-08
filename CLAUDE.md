# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A study project (Claude Certified Architect prep) building an agent that refines Jira-style epics end
to end: check an epic for ambiguity, publish clarifying questions, wait for answers, then run a
tool-using Claude agent that researches internal architecture docs and produces a solution design.
Lessons are added incrementally — expect references to "Step N" / "Lesson N" in comments and code.

Not a git repository (no `.git`). Treat it as a plain working directory — don't assume `git` commands
will work, and don't suggest commits/PRs unless the user initializes git first.

## Commands

```bash
# Build
dotnet build

# Run all tests (pure unit tests, fakes only — no API key, no network, no cost)
dotnet test

# Run a single test
dotnet test --filter "FullyQualifiedName~ClarityCheckServiceTests.MethodName"

# Set the Claude API key locally (only used when Claude:Auth = ApiKey)
cd src/RefineryAgent.Cli
dotnet user-secrets set "Claude:ApiKey" "sk-ant-..."

# Run the CLI (from the repo root)
dotnet run --project src/RefineryAgent.Cli -- --epic PROJ-42
```

`RefineryAgent.Cli/Program.cs` branches on command-line flags for ad-hoc testing of individual
lessons, independent of the main pipeline:
- `--search "words"` / `--read DOC:name` — query `IArchitectureKnowledge` directly.
- `--tool <name> --input '<json>'` — invoke `ArchitectureToolExecutor` with a raw tool-call payload,
  exactly as Claude would send it.
- `--design PROJ-42` — run `DesignAgent` end to end and print every tool call; writes the resulting
  design to `data/designs/{epic}.md`.
- No flags (or `--epic PROJ-42`) — run the normal pipeline via `RefinementOrchestrator`.

Exit codes from the main run: `0` success, `1` technical/config error, `2` clarity answer still
invalid after retries (needs a human), `3` a retryable integration error.

## Architecture

Three src projects, dependencies point inward — `Cli → Infrastructure → Core`. `Core` never
references `Infrastructure` (no Claude, no HTTP, no file I/O):

- **`RefineryAgent.Core`** — business rules and orchestration, defined purely against interfaces
  (`Abstractions/`): `IEpicSource`, `IClarityAnalyzer`, `IQuestionPublisher`, `IQuestionTracker`,
  `IArchitectureKnowledge`, `ISolutionDesigner`. Key services in `Services/`:
  - `RefinementOrchestrator` — top-level, idempotent pipeline driver. Re-reads state every call so
    it's safe to run repeatedly (cron/webhook): no questions yet → clarity check → publish questions
    (or straight to "ready for design" if the epic is clear); questions open → **the gate** stays
    closed (no Claude call, no cost); all resolved → gate opens.
  - `ClarityCheckService` — get epic → ask the analyzer → validate in code → bounded retry
    (`ClarityCheckOptions:MaxRetries`), feeding validation errors back to Claude as correction
    feedback on retry.
  - `ClarityIssueValidator` / `SolutionDesignValidator` — pure code validation of what Claude
    returns; never trust model output to be well-formed, and errors are fed back for a retry/fix
    loop rather than failing immediately.
- **`RefineryAgent.Infrastructure`** — everything that talks to the outside world:
  - `Claude/` — typed `HttpClient` (`ClaudeMessagesClient`) for the Anthropic Messages API, auth
    (`ClaudeAuthHandler` dispatches to either an `x-api-key` header or an Entra ID bearer token via
    `EntraTokenProvider`/Azure.Identity — see `ClaudeOptions.Auth`), `PromptLibrary` (loads prompt
    files), `DesignAgent` (the tool-use agent loop, see below), `ArchitectureToolExecutor` (executes
    tool calls Claude makes), `ClaudeUsageTracker` (token/call counters).
  - `Prompts/` — system prompts (`.md`) and tool schemas (`.json`) are data, not code. Edit these
    files to change agent behavior/criteria/output shape; they're loaded at runtime by
    `PromptLibrary` per `PromptOptions` in `appsettings.json`.
  - `Epics/` — `FileEpicSource` reads epics from markdown files (`EpicSource:Folder`, currently
    `Samples/`). A future lesson swaps in a Jira-backed `IEpicSource`.
  - `Local/` — `LocalQuestionStore` (file-backed `IQuestionPublisher` + `IQuestionTracker`) and
    `LocalArchitectureKnowledge` (file-backed `IArchitectureKnowledge`, searches
    `RefineryAgent.Cli/ArchitectureDocs/*.md`). Both are placeholders a later lesson will replace
    with real backends (e.g. Confluence).
- **`RefineryAgent.Cli`** — composition root: config binding + DI wiring (`Program.cs`), plus
  `appsettings.json`, `Samples/` (sample epics) and `ArchitectureDocs/` (sample architecture corpus
  used by the design agent).

Each project has its own `DependencyInjection.cs` with an `AddRefineryAgentX(configuration)`
extension method; `Program.cs` composes them. When adding a new service, register it in the
matching project's extension method, binding any options with `AddOptions<T>().Bind(...)`
`.ValidateDataAnnotations()`, and add the real section default to `appsettings.json`.

### The DesignAgent tool-use loop

`DesignAgent.RunAsync` (`Infrastructure/Claude/DesignAgent.cs`) is the agentic loop: Claude is given
`search_architecture_docs` / `read_architecture_doc` tools plus a `submit_solution_design` tool, and
researches until it calls submit. Key invariants to preserve when touching this code:
- The submission is validated in code (`SolutionDesignValidator`); a rejection is returned as an
  `is_error` tool_result with specific, fixable feedback — never a thrown exception — up to
  `DesignAgent:MaxSubmitAttempts`, after which `SolutionDesignRejectedException` surfaces to a human.
- `DesignAgent:MaxTurns` is a safety net, not the intended stop condition: the last turn forces
  `tool_choice` to `submit_solution_design`. `max_tokens` as a stop reason is always treated as an
  error (truncated output), never retried silently.
- Only documents actually read via `read_architecture_doc` (tracked in `documentsRead`) may be cited
  as sources in the final design — this is enforced by the validator, not just prompted for.
- `ArchitectureToolExecutor` must never let a tool call crash the loop: every failure becomes a
  `ToolOutcome` with `IsError` set so Claude can react, except truly unknown tool names.

### Configuration

Config precedence (later wins): `appsettings.json` → `appsettings.{Environment}.json` →
user-secrets → environment variables → command line. Secrets (API keys) must never go in
`appsettings.json` or be committed — use `dotnet user-secrets` locally or `Claude__ApiKey` env var
on a server.

`ClaudeOptions.Provider` selects `Anthropic` (api.anthropic.com) or `Foundry` (Claude hosted in
Microsoft Foundry); `ClaudeOptions.Auth` selects `ApiKey` or `EntraId` independently of provider.

## Testing conventions

- `tests/RefineryAgent.Core.Tests` is xunit, references only `RefineryAgent.Core` (no Infrastructure,
  no network) — tests use fakes against the `Core/Abstractions` interfaces.
- `tests/SolutionDesignValidatorTests.cs` lives outside the test project's folder and is pulled in
  via an explicit `<Compile Include>`/`<Link>` in the `.csproj` — keep that linkage in mind if you
  move or rename it.
