# TLine Design System

ესთეტიკური ცენტრის ჯავშნის სისტემის დიზაინ სისტემა.

---

## Aesthetic Direction

**Tone:** Warm Luxury — refined, calm, trustworthy. The interface should feel like walking into a well-appointed aesthetic center: clean surfaces, warm lighting, natural textures. Nothing clinical, nothing cold.

**Signature:** The warm brown palette (`#8b6f5c`) paired with cream backgrounds creates a distinctly non-digital feel — more boutique than SaaS. The Georgian script (Noto Sans Georgian) adds cultural specificity that grounds the entire experience.

**Key Principle:** *Quiet confidence.* Every element earns its place. No decorative noise, no gratuitous effects. The warmth comes from color and typography, not from ornamentation.

---

## System Overview

| Layer | Technology | Reference |
|-------|-----------|-----------|
| **Tokens** | Tailwind CSS v4 `@theme` | [`tokens.md`](./tokens.md) |
| **Components** | React 19 + TypeScript | [`components.md`](./components.md) |
| **Layout** | Sidebar + Mobile Nav | [`layout.md`](./layout.md) |
| **Style Guide** | Patterns & Conventions | [`style-guide.md`](./style-guide.md) |
| **Icons** | Lucide React | [`style-guide.md#icons`](./style-guide.md#icons) |
| **Typography** | Noto Sans Georgian | [`tokens.md#typography`](./tokens.md#typography) |

---

## File Map

```
docs/design/
├── README.md           ← You are here
├── tokens.md           ← Colors, typography, spacing, shadows, radii
├── components.md       ← Every UI component: API, variants, usage
├── layout.md           ← Page structure, responsive breakpoints, navigation
└── style-guide.md      ← Coding patterns, naming, do's & don'ts
```

---

## Quick Reference

### Color Palette (at a glance)

| Role | Token | Hex |
|------|-------|-----|
| Background | `cream-50` | `#faf5f0` |
| Surface | `white` | `#ffffff` |
| Border | `cream-200` | `#ebe0d3` |
| Primary | `primary-500` | `#8b6f5c` |
| Accent | `accent-500` | `#c97a7e` |
| Text | — | `#1f2937` |

### Component Inventory

| Component | Location | Status |
|-----------|----------|--------|
| Button | `~/components/ui/Button` | Complete |
| Input | `~/components/ui/Input` | Complete |
| Textarea | `~/components/ui/Textarea` | Complete |
| Select | `~/components/ui/Select` | Complete |
| Modal | `~/components/ui/Modal` | Complete (draggable) |
| ConfirmDialog | `~/components/ui/ConfirmDialog` | Complete |
| StatusBadge | `~/components/ui/Badge` | Complete |
| Sidebar | `~/components/layout/Sidebar` | Complete |
| Header | `~/components/layout/Header` | Complete |
| MobileNav | `~/components/layout/MobileNav` | Complete |
| CalendarView | `~/components/calendar/CalendarView` | Complete |
