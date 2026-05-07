static class HelpCatalog
{
    record CommandEntry(string Summary, string Syntax, string[] Examples, string[]? Notes = null);

    static readonly Dictionary<string, CommandEntry> Commands = new()
    {
        ["review"] = new(
            Summary: "Review C# code and suggest improvements",
            Syntax:  "<stdin> | dotnet-ai review",
            Examples:
            [
                "type Program.cs        | dotnet-ai review",
                "type MyService.cs      | dotnet-ai review",
                "# Save review to a markdown file",
                "type MyClass.cs        | dotnet-ai review > review.md",
                "# Review from clipboard (PowerShell)",
                "Get-Clipboard          | dotnet-ai review",
            ],
            Notes:
            [
                "Reads C# source code from stdin.",
                "Outputs review suggestions to stdout — safe to redirect or pipe further.",
            ]
        ),

        ["test"] = new(
            Summary: "Generate xUnit tests for C# code",
            Syntax:  "<stdin> | dotnet-ai test",
            Examples:
            [
                "type MyService.cs      | dotnet-ai test",
                "type Calculator.cs     | dotnet-ai test",
                "# Generate and save directly",
                "type UserService.cs    | dotnet-ai test > UserServiceTests.cs",
            ],
            Notes:
            [
                "Generates a full xUnit test class for the provided C# source.",
                "Use the file-save prompt after generation to skip the redirect.",
            ]
        ),

        ["fix"] = new(
            Summary: "Fix bugs in C# code",
            Syntax:  "<stdin> | dotnet-ai fix",
            Examples:
            [
                "type BuggyClass.cs     | dotnet-ai fix",
                "type Program.cs        | dotnet-ai fix",
                "# Fix and save result",
                "type ErrorClass.cs     | dotnet-ai fix > FixedClass.cs",
            ],
            Notes:
            [
                "Reads C# source from stdin and outputs corrected code.",
            ]
        ),

        ["commit"] = new(
            Summary: "Write a conventional commit message for a git diff",
            Syntax:  "git diff [--staged] | dotnet-ai commit",
            Examples:
            [
                "# Unstaged changes",
                "git diff               | dotnet-ai commit",
                "# Staged changes (most common)",
                "git diff --staged      | dotnet-ai commit",
                "# Specific file",
                "git diff HEAD~1 -- Program.cs | dotnet-ai commit",
                "# Copy message to clipboard (PowerShell)",
                "git diff --staged      | dotnet-ai commit | Set-Clipboard",
            ],
            Notes:
            [
                "Follows Conventional Commits format: feat, fix, refactor, chore, etc.",
                "Works best with focused, single-purpose diffs.",
            ]
        ),

        ["generate"] = new(
            Summary: "Generate C# code or EF Core database models from a prompt",
            Syntax:
            """
            dotnet-ai generate "<prompt>"
            echo "<prompt>" | dotnet-ai generate
            """,
            Examples:
            [
                "# General code generation",
                "dotnet-ai generate \"create a generic Result<T> type\"",
                "dotnet-ai generate \"implement a retry helper with exponential backoff\"",
                "dotnet-ai generate \"Email Service for SMTP using appsettings.json config\"",
                "dotnet-ai generate \"CQRS command handler base class with MediatR\"",
                "# Database / EF Core models",
                "dotnet-ai generate \"EF Core schema: blog with posts, comments, and tags\"",
                "dotnet-ai generate \"ออกแบบระบบ POS ประกอบด้วย products, orders, inventory\"",
                "dotnet-ai generate \"e-commerce: products, orders, customers, inventory\"",
                "# From stdin",
                "echo \"password hashing utility using PBKDF2\" | dotnet-ai generate",
            ],
            Notes:
            [
                "Prompt can be passed inline or piped via stdin. Any language is supported.",
                "Generated files are saved automatically — one file per C# type.",
                "JSON configuration blocks are saved to appsettings.json.",
                "If a file already exists, new types are merged in without duplicating usings.",
                "For EF Core output, required packages are checked before generation.",
            ]
        ),
    };

    public static void PrintGeneral()
    {
        W("dotnet-ai — AI-powered code assistant backed by local Ollama");
        W();
        W("Usage:");
        W("  dotnet-ai <command> [--help]");
        W("  dotnet-ai generate <prompt>             (inline or stdin)");
        W("  <stdin> | dotnet-ai <command>");
        W();
        W("Commands requiring stdin:");
        W("  review    Review C# code and suggest improvements");
        W("  test      Generate xUnit tests for C# code");
        W("  fix       Fix bugs in C# code");
        W("  commit    Write a conventional commit message for a diff");
        W();
        W("Code generation:");
        W("  generate  Generate C# code or EF Core database models from a prompt");
        W();
        W("Quick examples:");
        W("  type Program.cs         | dotnet-ai review");
        W("  git diff --staged       | dotnet-ai commit");
        W("  dotnet-ai generate \"create a generic Result<T> type\"");
        W("  dotnet-ai generate \"EF Core schema: blog with posts and comments\"");
        W();
        W("Run 'dotnet-ai <command> --help' for detailed examples per command.");
    }

    public static bool PrintCommand(string command)
    {
        if (!Commands.TryGetValue(command, out var entry))
        {
            Console.Error.WriteLine($"Error: Unknown command '{command}'");
            Console.Error.WriteLine("Run 'dotnet-ai --help' to see all commands.");
            return false;
        }

        W($"dotnet-ai {command} — {entry.Summary}");
        W();
        W("Syntax:");
        foreach (var line in entry.Syntax.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            W($"  {line}");
        W();
        W("Examples:");
        foreach (var example in entry.Examples)
            W(example.StartsWith('#') ? $"  {example}" : $"  {example}");

        if (entry.Notes is { Length: > 0 })
        {
            W();
            W("Notes:");
            foreach (var note in entry.Notes)
                W($"  {note}");
        }

        return true;
    }

    static void W(string line = "") => Console.Error.WriteLine(line);
}
