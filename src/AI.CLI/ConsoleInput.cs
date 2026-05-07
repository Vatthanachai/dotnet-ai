static class ConsoleInput
{
    /// <summary>
    /// Reads a line from the real console even when stdin is redirected (Windows: CONIN$).
    /// </summary>
    public static string ReadLine()
    {
        if (!Console.IsInputRedirected) return Console.ReadLine() ?? "";
        try
        {
            using var reader = new StreamReader(File.OpenRead("CONIN$"));
            return reader.ReadLine() ?? "";
        }
        catch { return ""; }
    }
}
