# Mandatory: Read Primitives Before Writing Code

BEFORE writing or editing ANY code, you MUST:

1. Identify which primitives apply using this table
2. Read each matching primitive file with the Read tool
3. Only then start writing code

## Trigger Table

| Changing... | Read primitive |
|-------------|---------------|
| Any C# code | `CSHARP_STYLE.md` |
| Controller | `MINIMAL_CONTROLLER.md` |
| Service logic, validation | `VALIDATION.md`, `EXCEPTION_HANDLING.md` |
| DTO (new or existing) | `DTO_CONVENTIONS.md` |
| Entity | `ENTITY_CONVENTIONS.md` |
| Data access (queries, EF Core) | `EF_DATA_ACCESS.md` |
| API response format | `API_RESPONSE.md` |
| Pagination / filtering | `PAGINATION_FILTERING.md` |
| Date / timezone | `DATE_TIME.md` |
| SMS | `SMS_PATTERNS.md` |
| Georgian text | `GEORGIAN_DOCS.md` |
| New endpoint (full) | `new-api-endpoint.md` composition |
| Git commit | `GIT_RULES.md` |

## After Writing Code

- Run `/check` skill before committing
- If 3+ files changed, run `code-reviewer` agent

## No Exceptions

"Small fix" is not an excuse to skip primitives. The table above applies to ALL changes.
