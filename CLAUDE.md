# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

`dotnet-ai` is a .NET 10 global CLI tool that proxies developer tasks to a local Ollama instance (DeepSeek Coder 6.7B). It detects the workspace tech stack, checks NuGet dependencies, streams AI responses, and auto-saves generated code into separate files with smart merge support.

**External requirement**: Ollama must be running at `http://localhost:11434` with `deepseek-coder:6.7b` pulled.

## Build & Run

```powershell
dotnet build                              # Debug build
dotnet build -c Release                   # Release build
dotnet run --project src/AI.CLI -- <cmd>  # Run without installing
dotnet publish -c Release                 # Standalone executable
```

## Commands

| Command | Input | Saves files? |
|---------|-------|--------------|
| `review` | stdin (C# code) | No — stdout only |
| `test` | stdin (C# code) | Via permission prompt |
| `fix` | stdin (C# code) | Via permission prompt |
| `commit` | stdin (git diff) | No — stdout only |
| `generate` | inline arg or stdin | Auto-save (split by type) |

```powershell
type Foo.cs          | dotnet-ai review
type Foo.cs          | dotnet-ai test
git diff --staged    | dotnet-ai commit
dotnet-ai generate "create a generic Result<T> type"
dotnet-ai generate "EF Core schema: blog with posts, comments, and tags"
dotnet-ai generate --help   # per-command detailed help
```

## Architecture

```
Program.cs            — entry point: return await new DotnetAi().RunAsync(args)
DotnetAi.cs           — orchestrator: parse → env check → dep check → input → [wrap] → generate → save
PromptCatalog.cs      — static map: command → prompt prefix, InlineArgCommands, AutoSaveCommands
HelpCatalog.cs        — per-command help text (dotnet-ai <cmd> --help)
EnvironmentChecker.cs — Ollama health check + workspace context injection
WorkspaceDetector.cs  — scans directory for project files, returns WorkspaceInfo
DependencyChecker.cs  — two-phase NuGet check: pre-generation (fixed by command) + post-generation
                         (inferred from generated usings and EF Core provider method calls)
DependencyCatalog.cs  — RequiredPackages (command → fixed packages),
                         NamespaceToPackage (using prefix → NuGet ID),
                         ProviderMethodToPackage (UseSqlServer/UseNpgsql/etc → NuGet ID)
FileWriteService.cs   — extracts code blocks (language-aware), routes to AutoSave/OfferSave
CodeSplitter.cs       — splits combined C# code into per-type files (class/record/interface/enum/struct);
                         JSON → appsettings.json; falls back to Generated.cs if no types found
SmartMerger.cs        — merges into existing files: C# deduplicates usings/skips existing types, JSON deep-merges
AiConfig.cs           — reads/writes ai-config.md (permanent write_files permission)
ConsoleInput.cs       — reads from real console even when stdin is redirected (Windows CONIN$)
Models.cs             — record types (WorkspaceInfo)
```

### Runtime flow per command

```
DotnetAi.RunAsync
  ├── parse command + --help routing
  ├── EnvironmentChecker.CheckAsync          → workspace context string
  ├── DependencyChecker.CheckCommandAsync    → pre-generation: install fixed packages (e.g. xunit for test)
  ├── ReadInputAsync                         → inline args or stdin
  ├── [WrapNonEnglishPrompt]                 → wraps non-Latin prompts with English code-gen directive
  ├── StreamGenerationAsync                  → stream chunks to stdout, collect buffer
  └── FileWriteService
        ├── AutoSaveAsync  (generate)
        │     ├── DependencyChecker.CheckFromCodeAsync  → post-gen: infer & install NuGet packages
        │     └── CodeSplitter.Split → WriteOrMergeAsync per file
        └── OfferSaveAsync (others)   → CheckPermission → CodeSplitter.Split → WriteOrMergeAsync
```

### Adding a new command

1. **`PromptCatalog.cs`** — add `["cmd"] = "prompt prefix\n"` to `Prefixes`
2. **`HelpCatalog.cs`** — add a `CommandEntry` to `Commands`
3. **`DependencyCatalog.cs`** — add `["cmd"] = ["Pkg.Name"]` if NuGet packages are required
4. If the command should accept inline args → add to `InlineArgCommands`
5. If the command should auto-save → add to `AutoSaveCommands`

No changes to `DotnetAi.cs` are needed for a new command.

### File save behavior

- **`generate`** (AutoSave): saves immediately, no permission prompt
  - One `.cs` file per top-level C# type (class, record, interface, enum, struct)
  - JSON code blocks → `appsettings.json` (auto-detects JSON mislabelled as `csharp` by model)
  - Falls back to `Generated.cs` when no named types are found
  - Post-generation NuGet inference: scans generated usings + EF Core provider calls, prompts to install missing packages
  - Existing file → `SmartMerger` (dedup usings, skip existing types, JSON deep-merge)
- **Other commands** (OfferSave): asks `[s]ession / [p]ermanent / [n]o`
  - Permanent permission stored in `ai-config.md` in the working directory

## Installing as a Global Tool

```powershell
dotnet pack -c Release
dotnet tool install --global --add-source ./src/AI.CLI/nupkg DotnetAI
```
