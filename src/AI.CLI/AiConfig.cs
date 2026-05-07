using System.Text;
using System.Text.RegularExpressions;

class AiConfig
{
    const string ConfigFile = "ai-config.md";

    public bool WriteFilesGranted { get; private set; }

    AiConfig(bool writeFilesGranted) => WriteFilesGranted = writeFilesGranted;

    public static AiConfig Load()
    {
        if (!File.Exists(ConfigFile)) return new AiConfig(false);

        var content = File.ReadAllText(ConfigFile);
        var granted = Regex.IsMatch(content, @"write_files\s*:\s*true", RegexOptions.IgnoreCase);
        return new AiConfig(granted);
    }

    public void GrantWritePermission()
    {
        WriteFilesGranted = true;
        var grantedOn = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");

        if (File.Exists(ConfigFile))
        {
            var existing = File.ReadAllText(ConfigFile);
            if (Regex.IsMatch(existing, @"write_files\s*:"))
            {
                var updated = Regex.Replace(existing, @"write_files\s*:.*", "write_files: true");
                File.WriteAllText(ConfigFile, updated, Encoding.UTF8);
                return;
            }
        }

        var content = $"""
            ---
            permissions:
              write_files: true
            ---

            # AI CLI Configuration

            This file is managed by `dotnet-ai`. Edit with care.

            ## Permissions

            | Permission | Description | Granted |
            |------------|-------------|---------|
            | `write_files` | Allow `dotnet-ai` to write generated code files to this workspace | {grantedOn} |
            """;

        File.WriteAllText(ConfigFile, content, Encoding.UTF8);
    }
}
