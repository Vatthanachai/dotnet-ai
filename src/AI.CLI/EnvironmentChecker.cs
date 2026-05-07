using OllamaSharp;

class EnvironmentChecker(OllamaApiClient ollama)
{
    public string WorkspaceContext { get; private set; } = "";

    public async Task<bool> CheckAsync(string model)
    {
        Console.Error.WriteLine("Checking environment...");

        var workspace = WorkspaceDetector.Detect(Directory.GetCurrentDirectory());
        Console.Error.WriteLine($"  Workspace : {workspace.Description}");
        Console.Error.WriteLine($"  Languages : {Format(workspace.Languages)}");
        Console.Error.WriteLine($"  Libraries : {Format(workspace.Libraries)}");

        if (!await CheckOllamaAsync(model)) return false;

        WorkspaceContext = workspace.Languages.Count > 0
            ? $"[Workspace: {string.Join(", ", workspace.Languages.Concat(workspace.Libraries))}]\n\n"
            : "";

        Console.Error.WriteLine();
        return true;
    }

    async Task<bool> CheckOllamaAsync(string model)
    {
        IEnumerable<OllamaSharp.Models.Model>? localModels;
        try
        {
            localModels = await ollama.ListLocalModelsAsync();
        }
        catch (HttpRequestException ex)
        {
            Console.Error.WriteLine($"  Ollama    : ERROR — cannot reach Ollama");
            Console.Error.WriteLine($"              Start Ollama with: ollama serve");
            Console.Error.WriteLine($"              ({ex.Message})");
            return false;
        }

        var baseName  = model.Split(':')[0];
        var available = localModels?.Any(m => m.Name.StartsWith(baseName, StringComparison.OrdinalIgnoreCase)) ?? false;

        if (!available)
        {
            Console.Error.WriteLine($"  Model     : ERROR — '{model}' is not pulled locally");
            Console.Error.WriteLine($"              Pull it with: ollama pull {model}");
            return false;
        }

        Console.Error.WriteLine($"  Model     : {model} OK");
        return true;
    }

    static string Format(List<string> items) =>
        items.Count > 0 ? string.Join(", ", items) : "none detected";
}
