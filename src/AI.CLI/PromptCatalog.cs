static class PromptCatalog
{
    static readonly Dictionary<string, string> Prefixes = new()
    {
        ["review"]   = "Review this C# code and suggest improvements:\n",
        ["test"]     = "Generate xUnit tests for this C# code:\n",
        ["fix"]      = "Fix bugs in this C# code:\n",
        ["commit"]   = "Write a conventional commit message for this diff:\n",
        ["generate"] = """
            You are a .NET code generator. Your output MUST contain ONLY code blocks.

            STRICT RULES — no exceptions:
            1. Output ```csharp and/or ```json code blocks ONLY — no prose, no greetings, no questions
            2. NEVER write "I would assist", "I can help", "could you clarify", or any conversational sentence
            3. NEVER ask for more information — generate your best-effort code immediately
            4. The requirement below may be in any language (Thai, Chinese, etc.) — understand it and generate code
            5. Generate EXACTLY what is asked — do not add unrelated classes, DbContext, or infrastructure

            REQUIREMENT (generate code now):

            """,
    };

    // Commands that accept a prompt as an inline argument or via stdin.
    public static readonly IReadOnlySet<string> InlineArgCommands =
        new HashSet<string> { "generate" };

    // Commands that auto-save generated files without a permission prompt.
    public static readonly IReadOnlySet<string> AutoSaveCommands =
        new HashSet<string> { "generate" };

    public static string? GetPrefix(string command) =>
        Prefixes.GetValueOrDefault(command);
}
