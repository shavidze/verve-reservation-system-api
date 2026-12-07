---
name: check
description: Build the Javshani solution and summarise errors and warnings with file and line. Use before committing.
disable-model-invocation: true
argument-hint: "[project path]"
allowed-tools: Bash(dotnet build *)
---

1. Run `dotnet build $ARGUMENTS` from the repo root (no argument: `dotnet build Javshani.sln`).
2. Parse the output:
   - **Errors** (`error CSxxxx`): list each as `CSxxxx: message - File.cs:line`. These must be fixed.
   - **Warnings** (`warning CSxxxx`): list each with a one-line explanation; point out warnings in
     files changed on this branch (`git diff --name-only main...HEAD`).
3. Summary:

```
## Build: SUCCESS / FAILED
Errors (N): ...
Warnings (N): ...
```
