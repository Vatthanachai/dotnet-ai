using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

static class SmartMerger
{
    // Matches using DIRECTIVES only — not `using var x = ...` statements.
    static readonly Regex UsingLine  = new(@"^using\s+(?:static\s+)?[\w][\w\.]*(?:\s*=\s*[\w][\w\.]*)?\s*;", RegexOptions.Multiline | RegexOptions.Compiled);
    static readonly Regex TypeHeader = new(@"(?:class|record|interface|enum|struct)\s+(\w+)",       RegexOptions.Compiled);

    public static string Merge(string existing, string incoming, string filename) =>
        Path.GetExtension(filename).ToLowerInvariant() switch
        {
            ".json" => MergeJson(existing, incoming),
            ".cs"   => MergeCSharp(existing, incoming),
            _       => AppendWithSeparator(existing, incoming, filename),
        };

    // ── C# ────────────────────────────────────────────────────────────────────

    static string MergeCSharp(string existing, string incoming)
    {
        var existingUsings = ParseUsings(existing);
        var incomingUsings = ParseUsings(incoming);
        var mergedUsings   = existingUsings.Union(incomingUsings).OrderBy(u => u).ToList();

        var existingTypes  = ParseTypeNames(existing);
        var newTypeBlocks  = ParseTypeBlocks(StripUsings(incoming))
                                .Where(t => !existingTypes.Contains(t.Name, StringComparer.OrdinalIgnoreCase))
                                .ToList();

        if (newTypeBlocks.Count == 0)
        {
            Console.Error.WriteLine("    (no new types — all definitions already exist, skipping)");
            return existing;
        }

        Console.Error.WriteLine($"    Adding {newTypeBlocks.Count} new type(s): {string.Join(", ", newTypeBlocks.Select(t => t.Name))}");

        var sb = new StringBuilder();
        foreach (var u in mergedUsings) sb.AppendLine(u);
        if (mergedUsings.Count > 0)     sb.AppendLine();
        sb.Append(StripUsings(existing).TrimStart());
        foreach (var t in newTypeBlocks)
        {
            sb.AppendLine();
            sb.AppendLine(t.Code.TrimEnd());
        }

        return sb.ToString();
    }

    static HashSet<string> ParseUsings(string code) =>
        [.. UsingLine.Matches(code).Select(m => m.Value.Trim())];

    static string StripUsings(string code) =>
        UsingLine.Replace(code, "").TrimStart('\n', '\r');

    static HashSet<string> ParseTypeNames(string code) =>
        [.. TypeHeader.Matches(code).Select(m => m.Groups[1].Value)];

    record TypeBlock(string Name, string Code);

    static List<TypeBlock> ParseTypeBlocks(string code)
    {
        var typeDecl = new Regex(
            @"^\s*(?:(?:public|internal|sealed|abstract|static|partial|protected|private)\s+)*(?:class|record|interface|enum|struct)\s+(\w+)",
            RegexOptions.Multiline | RegexOptions.Compiled
        );

        var result       = new List<TypeBlock>();
        var lines        = code.ReplaceLineEndings("\n").Split('\n');
        List<string>? cur = null;
        string? curName   = null;
        int depth         = 0;
        bool seenBrace    = false;

        foreach (var line in lines)
        {
            if (cur is null)
            {
                var m = typeDecl.Match(line);
                if (!m.Success) continue;
                curName   = m.Groups[1].Value;
                cur       = [line];
                seenBrace = false;
                depth     = BraceBalance(line);
                if (depth > 0 || HasOpenBrace(line)) seenBrace = true;
                if (seenBrace && depth <= 0) Flush();
                continue;
            }
            cur.Add(line);
            depth += BraceBalance(line);
            if (HasOpenBrace(line)) seenBrace = true;
            if (seenBrace && depth <= 0) Flush();
        }

        return result;

        void Flush()
        {
            result.Add(new TypeBlock(curName!, string.Join("\n", cur!).TrimEnd()));
            cur = null; curName = null; depth = 0; seenBrace = false;
        }
    }

    static int BraceBalance(string line)
    {
        int b = 0; bool inStr = false, inChr = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (!inStr && !inChr && c == '/' && i + 1 < line.Length && line[i + 1] == '/') break;
            if (!inChr  && c == '"')  { inStr = !inStr; continue; }
            if (!inStr  && c == '\'') { inChr = !inChr; continue; }
            if (!inStr  && !inChr) { if (c == '{') b++; else if (c == '}') b--; }
        }
        return b;
    }

    static bool HasOpenBrace(string line)
    {
        bool inStr = false, inChr = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (!inStr && !inChr && c == '/' && i + 1 < line.Length && line[i + 1] == '/') break;
            if (!inChr  && c == '"')  { inStr = !inStr; continue; }
            if (!inStr  && c == '\'') { inChr = !inChr; continue; }
            if (!inStr  && !inChr && c == '{') return true;
        }
        return false;
    }

    // ── JSON ──────────────────────────────────────────────────────────────────

    static string MergeJson(string existing, string incoming)
    {
        try
        {
            var existingNode = JsonNode.Parse(existing);
            var incomingNode = JsonNode.Parse(incoming);

            if (existingNode is JsonObject existingObj && incomingNode is JsonObject incomingObj)
            {
                var merged = DeepMerge(existingObj, incomingObj);
                return merged.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            }
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"    Warning: JSON merge failed ({ex.Message}) — appending instead.");
        }

        return AppendWithSeparator(existing, incoming, "appsettings.json");
    }

    static JsonObject DeepMerge(JsonObject existing, JsonObject incoming)
    {
        var result = new JsonObject();

        foreach (var (key, value) in existing)
            result[key] = incoming.TryGetPropertyValue(key, out var inVal) && inVal is JsonObject inObj && value is JsonObject exObj
                ? DeepMerge(exObj, inObj)
                : value?.DeepClone();

        foreach (var (key, value) in incoming)
            if (!result.ContainsKey(key))
                result[key] = value?.DeepClone();

        return result;
    }

    // ── Fallback ──────────────────────────────────────────────────────────────

    static string AppendWithSeparator(string existing, string incoming, string filename) =>
        existing.TrimEnd() + $"\n\n// ── appended by dotnet-ai ── {filename} ──\n\n" + incoming.TrimStart();
}
