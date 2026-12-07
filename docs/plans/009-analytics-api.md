# 009 - Analytics API for Payments Page

- **Status**: Completed
- **Priority**: High
- **Created**: 2026-02-19

## Context

ReportsPage ვერ ასრულებს პრაქტიკულ საჭიროებებს. საჭიროა ანალიტიკის API: ტოპ კლიენტები, პასიური კლიენტები, სპეციალისტის შედეგები.

## Approach

3 ახალი stored procedure + AnalyticsService/Controller (SUPERADMIN only).

## Key Files

### Create
- `docs/database/scripts/stored-procedures/035_GetTopClients.sql`
- `docs/database/scripts/stored-procedures/036_GetPassiveClients.sql`
- `docs/database/scripts/stored-procedures/037_GetSpecialistPerformance.sql`
- `src/Javshani.Application/DTOs/Analytics/AnalyticsDtos.cs`
- `src/Javshani.Application/Interfaces/IAnalyticsService.cs`
- `src/Javshani.Application/Services/AnalyticsService.cs`
- `src/Javshani.Api/Controllers/AnalyticsController.cs`

### Modify
- `src/Javshani.Application/DependencyInjection.cs`
- `src/Javshani.Persistence/Database/StoredProcedures.cs`

## Verification

- `dotnet build` — no errors/warnings
