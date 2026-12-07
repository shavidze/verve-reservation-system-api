# Plan: Connect Frontend to Backend API

**Status**: Completed
**Priority**: High
**Created**: 2026-02-15

## Context
Frontend (Next.js 16, `C:\Apps\tline\tline-reservation`) currently connects directly to MSSQL via `mssql` package in Next.js API routes. Backend (.NET 9, `C:\Apps\tline\tline-reservation-backend`) provides a REST API at `localhost:5006` with all the same functionality. Goal: rewrite the frontend API routes to call the backend instead of direct DB access.

## Approach
Keep Next.js API routes, rewrite internals to call .NET backend. Zero changes to page components.

### Key transformations:
1. Unwrap `ApiResponse<T>` wrapper
2. Flatten PagedResult to simple arrays
3. Nest appointment relations (flat → nested client/service objects)
4. Status normalization (PascalCase → UPPER_SNAKE for frontend)
5. Status reverse mapping (UPPER_SNAKE → PascalCase for backend)
6. Settings format conversion (array → Record)
7. SMS route mapping
8. Client detail enrichment (multiple backend calls)

## Key Files

| Action | File |
|--------|------|
| Create | `src/lib/api-client.ts` |
| Rewrite | `src/app/api/clients/route.ts` |
| Rewrite | `src/app/api/clients/[id]/route.ts` |
| Rewrite | `src/app/api/services/route.ts` |
| Rewrite | `src/app/api/services/[id]/route.ts` |
| Rewrite | `src/app/api/appointments/route.ts` |
| Rewrite | `src/app/api/appointments/[id]/route.ts` |
| Rewrite | `src/app/api/settings/route.ts` |
| Rewrite | `src/app/api/sms/route.ts` |
| Modify | `src/instrumentation.ts` |
| Modify | `.env` |
| Delete | `src/lib/db.ts`, `src/lib/sms/*` |
| Modify | `package.json` (remove deps) |

## Verification
1. `npm run build` — no TypeScript/import errors
2. Start backend + frontend, test all pages
