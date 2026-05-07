# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A lightweight .NET 10.0 CLI tool that proxies commands to a local Ollama instance (DeepSeek Coder 6.7B) for AI-powered code assistance. Installed as a global .NET tool named `dotnet-ai`.

**External requirement**: Ollama must be running at `http://localhost:11434` with the DeepSeek Coder 6.7B model loaded.

## Build & Run

```powershell
dotnet build                    # Debug build
dotnet build -c Release         # Release build
dotnet run -- <command>         # Run without installing
dotnet publish -c Release       # Produce standalone executable
```

## Supported Commands

The tool reads from stdin and routes based on the first argument:

```bash
git diff | dotnet-ai commit     # Generate conventional commit message
cat foo.cs | dotnet-ai review   # Review C# code
cat foo.cs | dotnet-ai test     # Generate xUnit tests
cat foo.cs | dotnet-ai fix      # Fix bugs
echo "..." | dotnet-ai generate # Generate code from prompt
```

## Architecture

`Program.cs` is the entire implementation (~46 lines):
1. Reads the command from `args[0]`
2. Reads piped content from stdin
3. Constructs a prompt string based on command
4. POSTs to `http://localhost:11434/api/generate` with model `deepseek-coder:6.7b`
5. Deserializes the JSON response and writes `response` field to stdout

No NuGet packages — only BCL (`System.Text.Json`, `System.Net.Http`).

## Installing as a Tool

```powershell
dotnet pack
dotnet tool install --global --add-source ./nupkg DotnetAI
```
