using System.Text;
using System.Text.Json;

var command = args.FirstOrDefault();

if (string.IsNullOrEmpty(command))
{
    Console.WriteLine("Usage: dotnet-ai [review|test|fix|commit]");
    return;
}


var input = Console.IsInputRedirected
    ? await Console.In.ReadToEndAsync()
    : "";

var prompt = command switch
{
    "review" => $"Review this C# code and suggest improvements:\n{input}",
    "test" => $"Generate xUnit tests for this C# code:\n{input}",
    "fix" => $"Fix bugs in this C# code:\n{input}",
    "commit" => $"Write a conventional commit message for this diff:\n{input}",
    _ => "Unknown command"
};

var http = new HttpClient();

var payload = new
{
    model = "deepseek-coder:6.7b",
    prompt = prompt,
    stream = false
};

var response = await http.PostAsync(
    "http://localhost:11434/api/generate",
    new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
);

var json = await response.Content.ReadAsStringAsync();

using var doc = JsonDocument.Parse(json);
var result = doc.RootElement.GetProperty("response").GetString();

Console.WriteLine(result);