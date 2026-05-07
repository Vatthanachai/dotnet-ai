using System.Text.RegularExpressions;

static class CodeSplitter
{
    static readonly Regex TypeDeclaration = new(
        @"^\s*(?:(?:public|internal|sealed|abstract|static|partial|protected|private)\s+)*(?:class|record|interface|enum|struct)\s+(\w+)",
        RegexOptions.Compiled | RegexOptions.Multiline
    );

    public record CodeBlock(string Language, string Code);

    /// <summary>
    /// Splits a list of language-tagged code blocks into (filename, content) pairs.
    /// JSON blocks → appsettings.json, C# blocks → one file per top-level type.
    /// Falls back to "Generated.cs" if no types are found.
    /// </summary>
    public static IReadOnlyList<(string Filename, string Content)> Split(IReadOnlyList<CodeBlock> blocks)
    {
        var result = new List<(string, string)>();

        // Classify each block: models sometimes label JSON as "csharp"
        var jsonBlocks = new List<string>();
        var csBlocks   = new List<string>();

        foreach (var b in blocks)
        {
            if (b.Language is "json" || (b.Language is "csharp" or "cs" or "" && IsJson(b.Code)))
                jsonBlocks.Add(b.Code);
            else if (b.Language is "csharp" or "cs" or "")
                csBlocks.Add(b.Code);
        }

        // JSON blocks → appsettings.json
        var jsonCode = string.Join("\n\n", jsonBlocks);
        if (!string.IsNullOrWhiteSpace(jsonCode))
            result.Add(("appsettings.json", jsonCode));

        // C# blocks → split by type
        var csCode = string.Join("\n\n", csBlocks);

        if (!string.IsNullOrWhiteSpace(csCode))
        {
            var header = ExtractHeader(csCode);
            var types  = ExtractTypes(csCode, header);

            result.AddRange(types.Count > 0
                ? types.Select(t => ($"{t.Name}.cs", t.Content))
                : [("Generated.cs", csCode)]);
        }

        return result;
    }

    // ── JSON detection ────────────────────────────────────────────────────────

    static readonly Regex CSharpKeyword = new(
        @"\b(class|interface|record|enum|struct|namespace|public|private|protected|internal|using\s+\w)\b",
        RegexOptions.Compiled
    );

    // Returns true when a block starts with { or [ and has no C# keywords — i.e. it is JSON
    // mislabelled as csharp by the model.
    static bool IsJson(string code)
    {
        var trimmed = code.TrimStart();
        return (trimmed.StartsWith('{') || trimmed.StartsWith('['))
               && !CSharpKeyword.IsMatch(code);
    }

    // ── Header (usings + file-scoped namespace) ───────────────────────────────

    // Matches using DIRECTIVES only (namespace imports / static imports / aliases).
    // Does NOT match using STATEMENTS such as `using var x = new Foo();`
    static readonly Regex UsingDirective = new(
        @"^using\s+(?:static\s+)?[\w][\w\.]*(?:\s*=\s*[\w][\w\.]*)?\s*;",
        RegexOptions.Compiled
    );

    static string ExtractHeader(string code)
    {
        var headerLines = Normalize(code)
            .Split('\n')
            .Where(l =>
            {
                var t = l.TrimStart();
                return UsingDirective.IsMatch(t) ||
                       (t.StartsWith("namespace ") && t.TrimEnd().EndsWith(';'));
            })
            .Select(l => l.TrimStart())
            .Distinct()
            .OrderBy(l => l);

        var joined = string.Join("\n", headerLines);
        return string.IsNullOrEmpty(joined) ? "" : joined + "\n\n";
    }

    // ── Type extraction (brace-depth tracking, line by line) ─────────────────

    record TypeBlock(string Name, string Content);

    static List<TypeBlock> ExtractTypes(string code, string header)
    {
        var result = new List<TypeBlock>();
        var lines  = Normalize(code).Split('\n');

        List<string>? current        = null;
        string?       currentName   = null;
        int           depth         = 0;
        bool          hasSeenBrace  = false; // guards against flush before the opening { is seen

        foreach (var line in lines)
        {
            if (current is null)
            {
                var m = TypeDeclaration.Match(line);
                if (!m.Success) continue;

                currentName  = m.Groups[1].Value;
                current      = [line];
                hasSeenBrace = false;
                depth        = BraceBalance(line);

                // Single-line type: { and } on the same line → net balance is 0,
                // but the brace WAS opened so the type is complete.
                if (depth > 0 || HasOpenBrace(line)) hasSeenBrace = true;
                if (hasSeenBrace && depth <= 0) Flush();
                continue;
            }

            current.Add(line);
            depth += BraceBalance(line);

            if (depth > 0) hasSeenBrace = true;
            if (hasSeenBrace && depth <= 0) Flush();
        }

        return result;

        void Flush()
        {
            result.Add(new TypeBlock(currentName!, header + string.Join("\n", current!).TrimEnd()));
            current     = null;
            currentName = null;
            depth       = 0;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    // Returns true if the line contains a { outside strings and comments.
    static bool HasOpenBrace(string line)
    {
        bool inString = false, inChar = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (!inString && !inChar && c == '/' && i + 1 < line.Length && line[i + 1] == '/') break;
            if (!inChar  && c == '"')  { inString = !inString; continue; }
            if (!inString && c == '\'') { inChar   = !inChar;   continue; }
            if (!inString && !inChar && c == '{') return true;
        }
        return false;
    }

    // Counts { minus } on a line, ignoring characters inside string literals and comments.
    static int BraceBalance(string line)
    {
        int balance   = 0;
        bool inString = false;
        bool inChar   = false;

        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (!inString && !inChar && c == '/' && i + 1 < line.Length && line[i + 1] == '/')
                break; // rest of line is a comment

            if (!inChar  && c == '"') { inString = !inString; continue; }
            if (!inString && c == '\'') { inChar = !inChar;   continue; }

            if (!inString && !inChar)
            {
                if (c == '{') balance++;
                else if (c == '}') balance--;
            }
        }

        return balance;
    }

    static string Normalize(string code) => code.ReplaceLineEndings("\n");
}
