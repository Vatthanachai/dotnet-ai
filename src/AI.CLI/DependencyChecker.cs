using System.Diagnostics;
using System.Text.RegularExpressions;

class DependencyChecker(string directory)
{
    static readonly Regex PackageRef  = new(@"<PackageReference\s+Include=""([^""]+)""",  RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex UsingLine   = new(@"^using\s+([\w\.]+)",                         RegexOptions.Multiline  | RegexOptions.Compiled);

    // ── Pre-generation check (fixed packages by command) ─────────────────────

    public async Task CheckCommandAsync(string command)
    {
        if (!DependencyCatalog.RequiredPackages.TryGetValue(command, out var required))
            return;

        await PromptAndInstallAsync(required);
    }

    // ── Post-generation check (inferred from generated code) ─────────────────

    public async Task CheckFromCodeAsync(string generatedCode)
    {
        var csprojFiles = Directory.GetFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly);
        if (csprojFiles.Length == 0) return;

        var inferred  = InferPackages(generatedCode);
        if (inferred.Count == 0) return;

        var installed = GetInstalledPackages(csprojFiles);
        var missing   = inferred.Where(p => !installed.Contains(p)).ToList();

        if (missing.Count == 0) return;

        Console.Error.WriteLine();
        await PromptAndInstallAsync(missing, csprojFiles[0]);
    }

    // ── Shared install flow ───────────────────────────────────────────────────

    async Task PromptAndInstallAsync(IReadOnlyList<string> required, string? csprojOverride = null)
    {
        var csprojFiles = Directory.GetFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly);
        if (csprojFiles.Length == 0) return;

        var csproj    = csprojOverride ?? csprojFiles[0];
        var installed = GetInstalledPackages(csprojFiles);
        var missing   = required.Where(p => !installed.Contains(p)).ToList();

        if (missing.Count == 0)
        {
            Console.Error.WriteLine("  Packages   : all required packages present");
            return;
        }

        Console.Error.WriteLine("  Packages   : missing required packages:");
        foreach (var pkg in missing)
            Console.Error.WriteLine($"               - {pkg}");
        Console.Error.WriteLine();
        Console.Error.Write("  Install missing packages now? [y/n]: ");

        var answer = ConsoleInput.ReadLine().Trim().ToLowerInvariant();
        Console.Error.WriteLine();

        if (answer is not ("y" or "yes"))
        {
            Console.Error.WriteLine("  Skipped. Remember to install them before building.");
            return;
        }

        foreach (var pkg in missing)
        {
            Console.Error.Write($"  + {pkg,-55}");
            var ok = await InstallPackageAsync(csproj, pkg);
            Console.Error.WriteLine(ok ? "OK" : "FAILED");
        }
    }

    // ── Package inference ─────────────────────────────────────────────────────

    static List<string> InferPackages(string code)
    {
        var packages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Match using statements → namespace prefix → NuGet package
        foreach (Match m in UsingLine.Matches(code))
        {
            var ns = m.Groups[1].Value;
            foreach (var (prefix, pkg) in DependencyCatalog.NamespaceToPackage)
                if (ns.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    packages.Add(pkg);
        }

        // Match EF Core provider method calls (e.g. UseSqlServer, UseSqlite)
        foreach (var (method, pkg) in DependencyCatalog.ProviderMethodToPackage)
            if (Regex.IsMatch(code, $@"\b{Regex.Escape(method)}\s*\("))
                packages.Add(pkg);

        return [.. packages];
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static HashSet<string> GetInstalledPackages(string[] csprojFiles)
    {
        var packages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in csprojFiles)
            foreach (Match m in PackageRef.Matches(File.ReadAllText(file)))
                packages.Add(m.Groups[1].Value);
        return packages;
    }

    static async Task<bool> InstallPackageAsync(string csprojPath, string packageName)
    {
        using var proc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName               = "dotnet",
                Arguments              = $"add \"{csprojPath}\" package {packageName}",
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true,
            }
        };
        proc.Start();
        await proc.WaitForExitAsync();
        return proc.ExitCode == 0;
    }
}
