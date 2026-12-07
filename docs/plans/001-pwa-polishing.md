# PWA + პოლიშინგი

**Status**: Completed
**Priority**: High
**Created**: 2026-02-15

## Context

პროექტის backend და frontend სრულად მუშაობს, მაგრამ PWA ფუნქციონალი (Service Worker, აიქონები, installability) არ არის დაყენებული. ასევე კლიენტის პროფილი read-only არის — რედაქტირება არ შეიძლება.

## Approach

### ნაწილი 1: PWA / Serwist Setup
- Serwist პაკეტების ინსტალაცია (@serwist/next + serwist)
- next.config.ts — withSerwist wrapper
- src/app/sw.ts — Service Worker (defaultCache, skipWaiting, clientsClaim)
- tsconfig.json — webworker lib + serwist types
- .gitignore — sw.js exclude
- PWA აიქონები (192x192, 512x512)

### ნაწილი 2: კლიენტის რედაქტირება
- Edit ღილაკი + Modal ფორმა clients/[id]/page.tsx-ში
- PUT /api/clients/{id} გამოძახება (endpoint უკვე არსებობს)

## Key Files

| ფაილი | მოქმედება |
|-------|----------|
| next.config.ts | withSerwist wrapper |
| src/app/sw.ts | **ახალი** — Service Worker |
| tsconfig.json | webworker lib + serwist types |
| .gitignore | sw.js exclude |
| public/icon-192.png | **ახალი** — PWA icon |
| public/icon-512.png | **ახალი** — PWA icon |
| src/app/clients/[id]/page.tsx | Edit modal დამატება |

## Verification

1. `npm run build` — წარმატებით, public/sw.js გენერირდება
2. Chrome DevTools > Application — Manifest + Service Worker
3. კლიენტის პროფილზე Edit → Modal → Save → toast
4. `npx biome check src/` — no errors
5. `npx tsc --noEmit` — no type errors
