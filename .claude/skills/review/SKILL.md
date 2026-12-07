---
name: review
description: Review changed C# code (working tree, a file, or the branch against main) with the code-reviewer agent and report findings by severity. Use when asked to review backend changes.
argument-hint: "[file | --branch]"
context: fork
agent: code-reviewer
---

Review the following scope using your checklist and the matching rules in `.claude/rules/`:

- No argument: uncommitted changes (`git diff HEAD --name-only`, `git diff HEAD`).
- `--branch`: everything on this branch (`git diff main...HEAD`).
- A path: that file or directory.

Scope: $ARGUMENTS

Return findings grouped as Critical / Suggestions / Good, each with file:line, and a final verdict.
