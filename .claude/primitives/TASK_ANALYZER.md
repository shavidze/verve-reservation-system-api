# Task Analyzer - TLine Reservation Backend

## როლი

ამოცანის ანალიზი და შესაბამისი primitive-ების შერჩევა.

## Keyword -> Primitive Mapping

| საკვანძო სიტყვა | Primitive(s) |
|------------------|-------------|
| controller, endpoint, API, route | MINIMAL_CONTROLLER, API_RESPONSE |
| service, business logic | CSHARP_STYLE, EF_DATA_ACCESS |
| DTO, request, response, record | DTO_CONVENTIONS |
| entity, model, domain | ENTITY_CONVENTIONS |
| database, schema, migration, table | EF_DATA_ACCESS |
| validation, validate, check, required | VALIDATION |
| error, exception, 404, 422, 409 | EXCEPTION_HANDLING |
| page, pagination, filter, search, list | PAGINATION_FILTERING |
| query, read, write, create, update, delete | EF_DATA_ACCESS |
| LINQ, EF Core, DbContext | EF_DATA_ACCESS |
| git, commit, branch | GIT_RULES |
| Georgian, ქართული, translate | GEORGIAN_DOCS |
| review, check code | code-reviewer (agent) |
| docs, documentation, API docs | docs-explorer (agent) |
| SMS, Twilio, reminder | SMS_PATTERNS, DATE_TIME |
| appointment, booking, schedule | VALIDATION (time conflicts), EF_DATA_ACCESS, DATE_TIME |
| client, customer | EF_DATA_ACCESS, VALIDATION |

## Task Type -> Workflow

### ახალი API Endpoint

1. `DTO_CONVENTIONS` -> DTOs შექმნა
2. `ENTITY_CONVENTIONS` -> Entity (თუ ახალი) + DbSet + ModelBuilder
3. `EF_DATA_ACCESS` -> Service logic (LINQ queries)
4. `MINIMAL_CONTROLLER` -> Controller
5. `API_RESPONSE` -> Response format
6. `VALIDATION` -> Validation rules
7. `EXCEPTION_HANDLING` -> Error handling

### ახალი Database Table

1. `ENTITY_CONVENTIONS` -> Entity class
2. `TenantDbContext` -> DbSet + `OnModelCreating` config
3. `dotnet ef migrations add ...` -> migration
4. `EF_DATA_ACCESS` -> Service queries

### Bug Fix

1. შესაბამისი primitive(s) ბაგის ტიპის მიხედვით
2. `EXCEPTION_HANDLING` -> error handling
3. `VALIDATION` -> validation fix

### Code Review

1. `code-reviewer` agent
2. ყველა primitive checklist

## ანალიზის ნაბიჯები

1. **წაიკითხე task** - რა სთხოვს
2. **ამოიცანი keywords** - რა ტიპის ამოცანაა
3. **შეარჩიე primitives** - mapping მიხედვით
4. **წაიკითხე primitives** - კონკრეტული instructions
5. **შეასრულე** - primitive-ების მიხედვით

## როდის გამოვიყენო?

ყოველთვის, როცა ახალ ამოცანას იწყებ.
