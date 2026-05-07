using System.Text;
using System.Text.RegularExpressions;

class FileWriteService(AiConfig config)
{
    static readonly Regex CodeBlockPattern =
        new(@"```(\w*)\n([\s\S]*?)```", RegexOptions.Multiline | RegexOptions.Compiled);

    // ── Auto-save (schema) ────────────────────────────────────────────────────

    public async Task AutoSaveAsync(string fullOutput)
    {
        var blocks = ExtractCodeBlocks(fullOutput);
        if (blocks.Count == 0)
        {
            Console.Error.WriteLine("\nWarning: No code blocks found — nothing saved.");
            return;
        }

        var files = CodeSplitter.Split(blocks);
        Console.Error.WriteLine($"\nSaving {files.Count} file(s)...");

        foreach (var (filename, content) in files)
            await WriteOrMergeAsync(filename, content);
    }

    // ── Offer save (generate / test / fix / review) ───────────────────────────

    public async Task OfferSaveAsync(string fullOutput)
    {
        var blocks = ExtractCodeBlocks(fullOutput);
        if (blocks.Count == 0) return;

        var files = CodeSplitter.Split(blocks);

        Console.Error.WriteLine();
        Console.Error.WriteLine($"Code was generated ({files.Count} file(s)). Save to disk?");

        foreach (var (f, _) in files)
            Console.Error.WriteLine($"  {(File.Exists(f) ? "[merge] " : "[new]   ")} {f}");

        Console.Error.WriteLine();

        if (!await CheckPermissionAsync())
        {
            Console.Error.WriteLine("  Skipped.");
            return;
        }

        foreach (var (filename, content) in files)
            await WriteOrMergeAsync(filename, content);
    }

    // ── Core write / merge ────────────────────────────────────────────────────

    static async Task WriteOrMergeAsync(string filename, string content)
    {
        if (!File.Exists(filename))
        {
            await File.WriteAllTextAsync(filename, content, Encoding.UTF8);
            Console.Error.WriteLine($"  Created : {Path.GetFullPath(filename)}");
            return;
        }

        Console.Error.WriteLine($"  Merging : {filename}");
        var existing = await File.ReadAllTextAsync(filename, Encoding.UTF8);
        var merged   = SmartMerger.Merge(existing, content, filename);
        await File.WriteAllTextAsync(filename, merged, Encoding.UTF8);
        Console.Error.WriteLine($"  Updated : {Path.GetFullPath(filename)}");
    }

    // ── Permission ────────────────────────────────────────────────────────────

    async Task<bool> CheckPermissionAsync()
    {
        if (config.WriteFilesGranted)
        {
            Console.Error.WriteLine("  (write_files permission already granted permanently)");
            return true;
        }

        Console.Error.Write("  Allow writing files? [s]ession / [p]ermanent / [n]o: ");
        var answer = ConsoleInput.ReadLine().Trim().ToLowerInvariant();
        Console.Error.WriteLine();

        if (answer != "p") return answer == "s";

        config.GrantWritePermission();
        Console.Error.WriteLine("  Permission saved to ai-config.md.");
        return true;
    }

    // ── Code block extraction (language-aware) ────────────────────────────────

    static List<CodeSplitter.CodeBlock> ExtractCodeBlocks(string output)
    {
        return CodeBlockPattern
            .Matches(output)
            .Select(m => new CodeSplitter.CodeBlock(
                Language: m.Groups[1].Value.Trim().ToLowerInvariant(),
                Code:     m.Groups[2].Value.TrimEnd()
            ))
            .Where(b => !string.IsNullOrWhiteSpace(b.Code))
            .ToList();
    }
}
