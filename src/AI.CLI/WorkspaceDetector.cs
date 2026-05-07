using System.Text.RegularExpressions;

static class WorkspaceDetector
{
    public static WorkspaceInfo Detect(string directory)
    {
        var topFiles = Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly)
                                .Select(Path.GetFileName)
                                .OfType<string>()
                                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var languages = new List<string>();
        var libraries = new List<string>();

        DetectDotNet(directory, topFiles, languages, libraries);
        DetectNodeJs(directory, topFiles, languages, libraries);
        DetectPython(directory, topFiles, languages, libraries);

        if (topFiles.Contains("go.mod"))                                             languages.Add("Go");
        if (topFiles.Contains("Cargo.toml"))                                         languages.Add("Rust");
        if (topFiles.Contains("pom.xml"))                                            languages.Add("Java / Maven");
        if (topFiles.Contains("build.gradle") || topFiles.Contains("build.gradle.kts")) languages.Add("Java/Kotlin / Gradle");

        var description = languages.Count > 0 ? Path.GetFileName(directory) : "No project files detected";
        return new WorkspaceInfo(description, languages, libraries);
    }

    static void DetectDotNet(string directory, HashSet<string> topFiles, List<string> languages, List<string> libraries)
    {
        var csprojFiles = Directory.GetFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly);
        var slnFiles    = Directory.GetFiles(directory, "*.sln*",   SearchOption.TopDirectoryOnly);
        if (csprojFiles.Length == 0 && slnFiles.Length == 0) return;

        var allContent = string.Concat(csprojFiles.Select(File.ReadAllText));
        var tfm        = Regex.Match(allContent, @"<TargetFrameworks?>(.*?)</TargetFrameworks?>").Groups[1].Value.Trim();

        languages.Add(string.IsNullOrEmpty(tfm) ? "C# / .NET" : $"C# / .NET ({tfm})");

        if (allContent.Contains("Microsoft.AspNetCore"))                                   libraries.Add("ASP.NET Core");
        if (allContent.Contains("EntityFrameworkCore") ||
            allContent.Contains("Microsoft.EntityFrameworkCore"))                          libraries.Add("EF Core");
        if (Regex.IsMatch(allContent, "xunit|NUnit|MSTest", RegexOptions.IgnoreCase))    libraries.Add("unit tests");
        if (allContent.Contains("Swashbuckle") || allContent.Contains("NSwag"))           libraries.Add("OpenAPI/Swagger");
        if (allContent.Contains("MassTransit"))                                            libraries.Add("MassTransit");
        if (allContent.Contains("Serilog"))                                                libraries.Add("Serilog");
    }

    static void DetectNodeJs(string directory, HashSet<string> topFiles, List<string> languages, List<string> libraries)
    {
        if (!topFiles.Contains("package.json")) return;

        var pkg = File.ReadAllText(Path.Combine(directory, "package.json"));
        languages.Add(topFiles.Contains("tsconfig.json") || pkg.Contains("\"typescript\"")
            ? "TypeScript"
            : "JavaScript / Node.js");

        if (pkg.Contains("\"react\""))                              libraries.Add("React");
        if (pkg.Contains("\"next\""))                               libraries.Add("Next.js");
        if (pkg.Contains("\"vue\""))                                libraries.Add("Vue");
        if (pkg.Contains("\"express\""))                            libraries.Add("Express");
        if (pkg.Contains("\"jest\"") || pkg.Contains("\"vitest\"")) libraries.Add("unit tests");
        if (pkg.Contains("\"prisma\""))                             libraries.Add("Prisma");
    }

    static void DetectPython(string directory, HashSet<string> topFiles, List<string> languages, List<string> libraries)
    {
        if (!topFiles.Contains("requirements.txt") &&
            !topFiles.Contains("pyproject.toml")   &&
            !topFiles.Contains("setup.py")) return;

        languages.Add("Python");

        if (!topFiles.Contains("pyproject.toml")) return;
        var py = File.ReadAllText(Path.Combine(directory, "pyproject.toml"));
        if (py.Contains("fastapi")) libraries.Add("FastAPI");
        if (py.Contains("django"))  libraries.Add("Django");
        if (py.Contains("pytest"))  libraries.Add("pytest");
    }
}
