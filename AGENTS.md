# Agent rules for Ableton Painter

- This repository is research-driven. Validate feasibility gates before adding product features.
- Do not turn the project into a general theme editor; `.ask` writing is only a fallback integration.
- Do not implement DLL injection, memory patching, executable modification, or undocumented process manipulation as the default design.
- Keep the shortcut configurable. Never assume that `Fn` is visible to Windows.
- Technical writing, code, commits, comments, and identifiers are in English.
- PowerShell changes: verify with the PowerShell parser and run the smallest safe smoke test.
- C# changes once scaffolded: run `dotnet build` and available tests before considering work complete.
- If checks cannot run because the .NET SDK or Ableton Live is unavailable, say exactly what was not verified.
