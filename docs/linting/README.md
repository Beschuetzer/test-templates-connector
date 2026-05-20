# Linting

This repository currently uses CSharpier for C# formatting. It is the only linting/formatting tool configured in the local .NET tool manifest at [.config/dotnet-tools.json](../../.config/dotnet-tools.json).

## How To Run

Run the repo script from the repository root:

```powershell
.\scripts\lint.ps1
```

If you want to run the tool directly, restore the local tool manifest first:

```powershell
dotnet tool restore
dotnet csharpier format .
```

To check formatting without changing files, use the CSharpier check mode directly:

```powershell
dotnet csharpier format --check .
```

## What It Covers

CSharpier formats C# source files and project files. There is not a separate repo-wide linter configured here beyond that formatter.
