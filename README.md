# dotnet-ai

AI-powered code assistant CLI for .NET developers, backed by a local [Ollama](https://ollama.ai) instance.

## Prerequisites

| Requirement | Details |
|-------------|---------|
| .NET 10 SDK | [Download](https://dotnet.microsoft.com/download) |
| Ollama | Running at `http://localhost:11434` |
| Model | `deepseek-coder:6.7b` pulled locally |

```powershell
ollama pull deepseek-coder:6.7b
ollama serve
```

## Installation

```powershell
git clone <repo>
cd AI-CLI
dotnet pack src/AI.CLI -c Release
dotnet tool install --global --add-source ./src/AI.CLI/nupkg DotnetAI
```

Verify:
```powershell
dotnet-ai --help
```

## Commands

### `generate` — Generate C# code or EF Core database models

Accepts a prompt as an inline argument or via stdin. Generated files are saved automatically — one file per C# type. Existing files are merged intelligently.

```powershell
# General code generation
dotnet-ai generate "create a generic Result<T> type"
dotnet-ai generate "Email Service for SMTP reading config from appsettings.json"
dotnet-ai generate "implement a retry helper with exponential backoff"

# EF Core Code First models
dotnet-ai generate "EF Core schema: blog with posts, comments, and tags"

# Non-English prompts — automatically wrapped with a code generation directive
dotnet-ai generate "ออกแบบระบบ POS ประกอบด้วย products, orders, inventory"

# Via stdin
echo "CQRS command handler base class with MediatR" | dotnet-ai generate
```

**Output:**
- Each C# type (class, record, interface, enum, struct) is saved to its own `.cs` file
- JSON configuration blocks are saved to `appsettings.json` (auto-detected even if the model labels the block as `csharp`)
- Falls back to `Generated.cs` if the output contains no named types
- If a file already exists, new types are merged in (no duplicate `using` statements, no duplicate type definitions)
- After saving, any missing NuGet packages referenced in the generated code are detected and offered for install

---

### `review` — Review C# code

```powershell
type Program.cs | dotnet-ai review
Get-Clipboard   | dotnet-ai review
type MyService.cs | dotnet-ai review > review.md
```

---

### `test` — Generate xUnit tests

```powershell
type MyService.cs   | dotnet-ai test
type Calculator.cs  | dotnet-ai test
```

---

### `fix` — Fix bugs in C# code

```powershell
type BuggyClass.cs | dotnet-ai fix
type Program.cs    | dotnet-ai fix
```

---

### `commit` — Write a conventional commit message

```powershell
git diff --staged | dotnet-ai commit
git diff          | dotnet-ai commit
git diff --staged | dotnet-ai commit | Set-Clipboard
```

---

## Environment Check

Every command runs an automatic environment check before executing:

```
Checking environment...
  Workspace : MyProject
  Languages : C# / .NET (net8.0)
  Libraries : ASP.NET Core, EF Core
  Packages  : all required packages present
  Model     : deepseek-coder:6.7b  OK
```

NuGet packages are checked in two phases:

1. **Pre-generation** — fixed packages required by the command (e.g. `xunit` for `test`)
2. **Post-generation** (generate only) — packages inferred from the generated code: namespace prefixes (`using MediatR`, `using MongoDB.Driver`, etc.) and EF Core provider method calls (`UseSqlServer`, `UseNpgsql`, `UseSqlite`, …)

If packages are missing, the tool prompts to install them:

```
  Packages   : missing required packages:
               - Microsoft.EntityFrameworkCore
               - Microsoft.EntityFrameworkCore.SqlServer

  Install missing packages now? [y/n]:
```

## File Write Permissions

For commands that can save files (`test`, `fix`, `review`), the tool asks for permission before writing:

```
  Allow writing files? [s]ession / [p]ermanent / [n]o:
```

Choosing **permanent** stores the permission in `ai-config.md` in the current directory:

```markdown
---
permissions:
  write_files: true
---
```

The `generate` command always saves automatically — no permission prompt.

## Per-Command Help

```powershell
dotnet-ai --help
dotnet-ai generate --help
dotnet-ai commit --help
dotnet-ai review --help
```

## Workspace Context

The tool detects the current project's tech stack and injects it into every prompt, so the AI knows to use the right frameworks and patterns:

| Detected from | Injected context |
|---------------|-----------------|
| `*.csproj` / `*.sln` | C# / .NET version |
| `Microsoft.AspNetCore.*` | ASP.NET Core |
| `Microsoft.EntityFrameworkCore` | EF Core |
| `xunit` / `NUnit` / `MSTest` | unit tests |
| `Swashbuckle` / `NSwag` | OpenAPI/Swagger |
| `MassTransit` | MassTransit |
| `Serilog` | Serilog |
| `package.json` + `tsconfig.json` | TypeScript |
| `react` / `next` / `vue` / `express` in package.json | React / Next.js / Vue / Express |
| `prisma` in package.json | Prisma |
| `pyproject.toml` / `requirements.txt` | Python |
| `fastapi` / `django` / `pytest` in pyproject.toml | FastAPI / Django / pytest |
| `go.mod` | Go |
| `Cargo.toml` | Rust |
| `pom.xml` | Java / Maven |
| `build.gradle` / `build.gradle.kts` | Java/Kotlin / Gradle |

## File Structure

```
src/AI.CLI/
├── Program.cs             Entry point
├── DotnetAi.cs            Main orchestrator; non-English prompt wrapping
├── PromptCatalog.cs       Command → prompt prefix mapping
├── HelpCatalog.cs         Per-command help text
├── EnvironmentChecker.cs  Ollama + workspace validation
├── WorkspaceDetector.cs   Tech stack detection (.NET, Node, Python, Go, Rust, Java)
├── DependencyChecker.cs   Two-phase NuGet check: pre-generation + post-generation inference
├── DependencyCatalog.cs   RequiredPackages, NamespaceToPackage, ProviderMethodToPackage
├── FileWriteService.cs    Code extraction & file saving (AutoSave / OfferSave)
├── CodeSplitter.cs        Split output into per-type files; JSON → appsettings.json
├── SmartMerger.cs         Intelligent file merging (C# dedup, JSON deep-merge)
├── AiConfig.cs            ai-config.md read/write
├── ConsoleInput.cs        Console input (works when stdin is redirected)
└── Models.cs              Shared record types
```

## License

MIT
