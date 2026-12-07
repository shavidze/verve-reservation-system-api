# Style Guide

კოდირების კონვენციები, პატერნები და UX მითითებები.

---

## Component Conventions

### File Structure

```typescript
'use client';  // ← only if component uses hooks/events

import { Icon } from 'lucide-react';           // 1. External packages
import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Button } from '~/components/ui/Button'; // 2. Internal imports (~/*)
import { ka } from '~/i18n/ka';
import { cn } from '~/lib/utils';
import type { Model } from '../generated/...';   // 3. Types (last)
```

### Named Exports

All components use **named exports** (not default), except page components:

```typescript
// Components
export function Button({ ... }: ButtonProps) { }
export function Modal({ ... }: ModalProps) { }

// Pages (Next.js requirement)
export default function ServicesPage() { }
```

### Props Interface

```typescript
interface ComponentProps {
  required: string;
  optional?: string;
  children: ReactNode;
  className?: string;  // Always support className
}
```

### Utility: `cn()`

Use `cn()` (clsx + tailwind-merge) for conditional/merged classes:

```typescript
import { cn } from '~/lib/utils';

className={cn(
  'base-classes',
  condition && 'conditional-classes',
  className,  // Allow external override
)}
```

---

## Tailwind Conventions

### Tailwind-Only Styling

**No CSS modules, no styled-components, no inline styles** (except Modal drag transform).

All styling through Tailwind utility classes. Custom values only via `@theme` tokens.

### Class Ordering

Follow logical grouping (Biome auto-formats):

```
layout → display → sizing → spacing → border → background → text → effects → states
```

Example:
```html
<div class="flex items-center gap-3 px-4 py-2 border border-cream-200 rounded-lg bg-white text-sm text-gray-700 hover:bg-cream-50 transition-colors">
```

### Responsive Pattern

Mobile-first. Add breakpoint prefixes for larger screens:

```html
<!-- Mobile: p-4, Desktop: p-6 -->
<main class="p-4 md:p-6">

<!-- Mobile: 1 col, sm: 2 col, lg: 3 col -->
<div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">

<!-- Mobile: hidden, md: visible -->
<aside class="hidden md:flex md:w-60 lg:w-64">
```

---

## Icons

### Library: Lucide React

```typescript
import { Calendar, Plus, ArrowLeft } from 'lucide-react';
```

### Sizing Convention

| Context | Size | Example |
|---------|------|---------|
| Inside buttons | `16` | `<Plus size={16} />` |
| Inline with text | `14` | `<Phone size={14} />` |
| Section headers | `18-20` | `<Calendar size={18} />` |
| Large avatar area | `24` | `<User size={24} />` |
| Navigation | `20` | `<Settings size={20} />` |

### Icon + Text Pattern

```tsx
<span className="flex items-center gap-1">
  <Clock size={14} />
  {duration} {ka.service.minutes}
</span>
```

### Commonly Used Icons

| Icon | Usage |
|------|-------|
| `ArrowLeft` | Back navigation |
| `Plus` | Add action buttons |
| `Pencil` | Edit buttons |
| `X` | Close/dismiss |
| `Calendar` | Date-related |
| `Clock` | Duration/time |
| `Phone` | Phone numbers |
| `User` / `Users` | Client-related |
| `Scissors` | Services |
| `Search` | Search inputs |
| `Check` | Completed steps |
| `ChevronLeft` / `ChevronRight` | Date navigation |
| `Wifi` / `WifiOff` | Online status |
| `GripHorizontal` | Drag handle (Modal) |
| `AlertTriangle` | Warning/confirm dialogs |
| `Loader2` | Loading spinner (`animate-spin`) |
| `ClipboardList` | Appointments |
| `Settings` | Settings |

---

## Internationalization

### Single Language: Georgian

All UI text lives in `src/i18n/ka.ts`. **Never hardcode Georgian strings in components** — always reference `ka.*`:

```typescript
import { ka } from '~/i18n/ka';

// Good
<h1>{ka.service.list}</h1>
<Button>{ka.common.save}</Button>

// Acceptable for one-off strings
toast.success('სერვისი განახლდა');
```

### Structure

```typescript
ka.app.*          // App name, subtitle
ka.nav.*          // Navigation labels
ka.appointment.*  // Appointment-related
ka.status.*       // Status labels (SCHEDULED, etc.)
ka.client.*       // Client fields
ka.service.*      // Service fields
ka.calendar.*     // Calendar labels
ka.common.*       // Shared: save, cancel, edit, etc.
ka.sms.*          // SMS status labels
ka.booking.*      // Multi-step booking flow
ka.confirmDialog.* // Confirmation dialog messages
```

---

## Data Patterns

### Fetching

Client-side fetching with `useState` + `useEffect`:

```typescript
const [data, setData] = useState<Type[]>([]);
const [loading, setLoading] = useState(true);

useEffect(() => {
  fetch('/api/endpoint')
    .then((res) => res.json())
    .then(setData)
    .catch(() => {})
    .finally(() => setLoading(false));
}, []);
```

### Loading States

Skeleton placeholders for lists/grids:

```tsx
{loading
  ? Array.from({ length: 6 }, (_, i) => (
      <div key={`skeleton-${i}`} className="h-32 bg-cream-100 rounded-xl animate-pulse" />
    ))
  : items.map(item => (/* render item */))}
```

Text placeholder for single content:

```tsx
if (loading) {
  return <div className="p-8 text-center text-gray-400">{ka.common.loading}</div>;
}
```

### Empty States

```tsx
{items.length === 0 && (
  <div className="p-6 text-center text-gray-400">{ka.common.noData}</div>
)}
```

### Form Submission

```typescript
const [submitting, setSubmitting] = useState(false);

const handleSubmit = async (e: React.FormEvent) => {
  e.preventDefault();
  setSubmitting(true);

  try {
    const res = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(form),
    });
    if (!res.ok) throw new Error();

    toast.success(ka.common.success);
    onClose();
    reload();
  } catch {
    toast.error(ka.common.error);
  } finally {
    setSubmitting(false);
  }
};
```

---

## UX Patterns

### Destructive Actions

**Always** show a `ConfirmDialog` before:
- Cancelling an appointment
- Marking no-show
- Deleting any record

Pattern:
```tsx
const [confirmAction, setConfirmAction] = useState<string | null>(null);

// Button triggers confirmation, not direct action
<Button variant="danger" onClick={() => setConfirmAction('cancel')}>

// Dialog handles actual action
<ConfirmDialog
  isOpen={confirmAction === 'cancel'}
  onClose={() => setConfirmAction(null)}
  onConfirm={handleCancel}
  variant="danger"
/>
```

### Edit Flow

1. Pencil icon button on the item
2. Modal opens with pre-filled form
3. Save → toast success → modal closes → list reloads

### Navigation

- Detail pages: Back button (`ArrowLeft`) using `router.back()`
- Client names in appointment details: link to client profile
- Calendar appointments: link to appointment detail

### Online/Offline

Header shows connection status pill. SMS features are online-only; all other features work offline (SQLite is local).

---

## Do's and Don'ts

### Do

- Use `cream-*` tokens for backgrounds and borders (not plain `gray-*`)
- Use `primary-*` for all brand-colored elements
- Use `rounded-xl` for cards, `rounded-lg` for buttons/inputs
- Use `border border-cream-200` instead of shadows for card elevation
- Show loading states for all async operations
- Use `ConfirmDialog` for destructive actions
- Keep all text in `ka.ts`

### Don't

- Don't use `gray-*` for backgrounds (use `cream-*`)
- Don't add box-shadows to cards (use borders)
- Don't hardcode Georgian text in components
- Don't use CSS modules or styled-components
- Don't directly execute destructive actions without confirmation
- Don't mix `default export` with utility components (only pages)
- Don't forget `type="button"` on non-submit buttons in forms
