using System.Text;
using OllamaSharp;

class DotnetAi
{
    const string OllamaUrl = "http://localhost:11434";
    const string Model     = "deepseek-coder:6.7b";

    public async Task<int> RunAsync(string[] args)
    {
        var command = args.FirstOrDefault();

        if (string.IsNullOrEmpty(command) || command is "-h" or "--help")
        {
            HelpCatalog.PrintGeneral();
            return 0;
        }

        // dotnet-ai <command> --help
        if (args.Length >= 2 && args[1] is ("-h" or "--help"))
            return HelpCatalog.PrintCommand(command) ? 0 : 1;

        var promptPrefix = PromptCatalog.GetPrefix(command);
        if (promptPrefix is null)
        {
            Console.Error.WriteLine($"Error: Unknown command '{command}'");
            Console.Error.WriteLine("Run 'dotnet-ai --help' for usage.");
            return 1;
        }

        var ollama     = new OllamaApiClient(OllamaUrl, Model);
        var envChecker = new EnvironmentChecker(ollama);

        if (!await envChecker.CheckAsync(Model)) return 1;

        var depChecker = new DependencyChecker(Directory.GetCurrentDirectory());
        await depChecker.CheckCommandAsync(command);

        var input = await ReadInputAsync(command, args);
        if (input is null) return 1;

        // Wrap non-Latin prompts with an English directive so the model understands
        // this is a coding task and stops treating it as a conversation.
        // A separate translation call is unreliable with a 6.7B model — wrapping works better.
        if (PromptCatalog.InlineArgCommands.Contains(command) && NeedsTranslation(input))
            input = WrapNonEnglishPrompt(input);

        string output;
        try
        {
            output = await StreamGenerationAsync(ollama, envChecker.WorkspaceContext + promptPrefix + input);
        }
        catch (HttpRequestException ex)
        {
            Console.Error.WriteLine($"Error: Lost connection to Ollama: {ex.Message}");
            return 1;
        }

        var fileWriter = new FileWriteService(AiConfig.Load());

        if (PromptCatalog.AutoSaveCommands.Contains(command))
        {
            await depChecker.CheckFromCodeAsync(output);
            await fileWriter.AutoSaveAsync(output);
        }
        else
        {
            await fileWriter.OfferSaveAsync(output);
        }

        return 0;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    // Anything outside Latin Extended-B (U+024F) — Thai, Chinese, Arabic, etc.
    static bool NeedsTranslation(string text) => text.Any(c => c > 0x024F);

    // Wraps a non-English prompt with an English directive so the model treats
    // it as a code generation task instead of a conversational request.
    static string WrapNonEnglishPrompt(string text)
    {
        Console.Error.WriteLine("  Non-English prompt detected — wrapping with code generation directive.");
        Console.Error.WriteLine();
        return $"[C# CODE GENERATION TASK — output code blocks only, no questions]\n{text}";
    }

    static async Task<string> StreamGenerationAsync(OllamaApiClient ollama, string prompt)
    {
        var buffer = new StringBuilder();
        await foreach (var chunk in ollama.GenerateAsync(prompt))
        {
            var text = chunk?.Response;
            Console.Write(text);
            buffer.Append(text);
        }
        Console.WriteLine();
        return buffer.ToString();
    }

    static async Task<string?> ReadInputAsync(string command, string[] args)
    {
        if (PromptCatalog.InlineArgCommands.Contains(command) && args.Length > 1)
        {
            var prompt = string.Join(" ", args.Skip(1).Where(a => a is not ("-h" or "--help")));
            if (!string.IsNullOrWhiteSpace(prompt))
                return prompt;
        }

        if (!Console.IsInputRedirected)
        {
            var hint = PromptCatalog.InlineArgCommands.Contains(command)
                ? $"Pipe a prompt via stdin or pass it inline: dotnet-ai {command} \"<prompt>\""
                : "Pipe code or a diff via stdin.";
            Console.Error.WriteLine($"Error: No input provided. {hint}");
            return null;
        }

        var input = await Console.In.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(input))
        {
            Console.Error.WriteLine("Error: stdin was empty.");
            return null;
        }

        return input;
    }
}
