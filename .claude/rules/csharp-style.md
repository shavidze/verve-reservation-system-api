---
paths:
  - "src/**/*.cs"
---

# C# style

- File-scoped namespace first, then `using` directives (Microsoft.* before Javshani.*):
  ```csharp
  namespace Javshani.Application.Services;

  using Microsoft.EntityFrameworkCore;
  using Javshani.Common.Exceptions;
  ```
- 4-space indentation. Nullable reference types on: `string?` for optional, `= string.Empty` for
  required strings, `= null!` for required navigation properties, `= []` for collections.
- Naming: PascalCase types/methods/properties/constants, `IPascalCase` interfaces,
  `_camelCase` private fields, camelCase parameters and locals. Async methods end in `Async`.
- Constructor injection into `private readonly` fields (the existing style; keep it consistent).
- Prefer `var` when the type is obvious, collection expressions (`[]`), `is null` / `is not null`,
  expression-bodied members for one-liners, `switch` expressions.
- Async all the way: `await` every async call; never `.Result`, `.Wait()` or `async void`.
- Comments only where the logic is not obvious. Self-explanatory code first.
- Developer-facing log messages may be English or Georgian (both exist); user-facing text is Georgian
  (see `georgian-text.md`). Use structured logging placeholders: `_logger.LogInformation("... {Id}", id)`.
