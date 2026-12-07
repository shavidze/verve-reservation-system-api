# 002 — Prisma → MSSQL (raw) მიგრაცია

**Status:** Completed
**Priority:** High
**Created:** 2026-02-15

## Context

Prisma ORM-ის მოშორება და პირდაპირ MSSQL-თან მუშაობა `mssql` npm პაკეტით, Czaba-ს პატერნით (stored procedures, error codes, SQL agent). ლოკალური SQL Server Express ახლა, Azure SQL მოგვიანებით.

## Approach

1. SQL Agent კოპირება და ადაპტაცია Czaba-დან
2. Prisma-ს მოშორება (schema, seed, generated, deps)
3. `mssql` ინსტალაცია + connection pool (`src/lib/db.ts`)
4. SQL Scripts: 5 ცხრილი, 13 SP, 2 seed
5. TypeScript interfaces (`src/lib/types.ts`) — `id: number` (INT IDENTITY)
6. API routes გადაწერა (8 ფაილი)
7. SMS system გადაწერა (sender.ts, queue-processor.ts)
8. Frontend type imports განახლება (7 ფაილი)

## Key Files

**ახალი:**
- `.claude/agents/sql-agent.md`
- `src/lib/db.ts`
- `src/lib/types.ts`
- `docs/database/scripts/tables/*.sql` (5)
- `docs/database/scripts/stored-procedures/*.sql` (13)
- `docs/database/scripts/seeds/*.sql` (2)

**წაშლა:**
- `prisma/schema.prisma`
- `prisma/seed.ts`
- `generated/`
- `src/lib/prisma.ts`

**შეცვლა:**
- `.env`
- `package.json`
- `next.config.ts`
- `src/app/api/**/*.ts` (8 ფაილი)
- `src/lib/sms/sender.ts`
- `src/lib/sms/queue-processor.ts`
- `src/app/**/page.tsx` (6 ფაილი)
- `src/components/calendar/CalendarView.tsx`

## Verification

1. SQL Server-ში DB შექმნა + ცხრილები + SP-ები + seeds
2. `npm run dev` → აპლიკაცია მუშაობს MSSQL-ით
3. `npm run build` — წარმატებით
4. `npx tsc --noEmit` + `npx biome check src/`
