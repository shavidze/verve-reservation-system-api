# Layout System

გვერდების სტრუქტურა, responsive ქცევა და ნავიგაციის პატერნი.

---

## Root Layout

**File:** `src/app/layout.tsx`

```
┌──────────────────────────────────────────────┐
│  ┌──────────┐  ┌──────────────────────────┐  │
│  │           │  │  Header (h-14)           │  │
│  │  Sidebar  │  ├──────────────────────────┤  │
│  │  (w-60)   │  │                          │  │
│  │           │  │  Main Content            │  │
│  │  hidden   │  │  (p-4 md:p-6)            │  │
│  │  below md │  │                          │  │
│  │           │  │                          │  │
│  └──────────┘  └──────────────────────────┘  │
│                                              │
│  ┌──────────────────────────────────────────┐│
│  │  MobileNav (fixed bottom, md:hidden)     ││
│  └──────────────────────────────────────────┘│
└──────────────────────────────────────────────┘
```

### Implementation

```tsx
<div className="flex min-h-screen bg-cream-50">
  <Sidebar />
  <div className="flex-1 flex flex-col min-h-screen">
    <Header />
    <main className="flex-1 p-4 md:p-6 pb-20 md:pb-6">
      {children}
    </main>
  </div>
</div>
<MobileNav />
<Toaster position="top-right" />
```

### Key Details

- `pb-20` on mobile: extra bottom padding for MobileNav clearance
- `pb-6` on desktop: normal padding when MobileNav is hidden
- `min-h-screen` on both flex container and content column ensures full-height

---

## Responsive Breakpoints

### Mobile (< 768px)

- Sidebar hidden
- MobileNav visible (fixed bottom tab bar)
- Header shows app name
- Content: `p-4`, single column grids
- Modal: near full-width (`w-[calc(100%-2rem)]`)

### Tablet / Desktop (>= 768px)

- Sidebar visible (`md:w-60 lg:w-64`)
- MobileNav hidden
- Header: app name hidden (Sidebar has it)
- Content: `p-6`, multi-column grids

### Grid Patterns

```tsx
// Service cards: 1 → 2 → 3 columns
<div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">

// Form row: always 2 columns
<div className="grid grid-cols-2 gap-3">

// Info blocks: always 2 columns
<div className="grid grid-cols-2 gap-4">
```

---

## Page Patterns

### List Page (Clients, Appointments, Services)

```
┌─────────────────────────────────────┐
│  Title                    [Action]  │
├─────────────────────────────────────┤
│                                     │
│  Grid / List of items               │
│                                     │
└─────────────────────────────────────┘
```

```tsx
<div className="space-y-4">
  <div className="flex items-center justify-between">
    <h1 className="text-2xl font-bold text-gray-900">{title}</h1>
    <Button onClick={onAction}>
      <Plus size={16} />
      {ka.common.add}
    </Button>
  </div>
  {/* Content */}
</div>
```

### Detail Page (Client Profile, Appointment Details)

```
┌─────────────────────────────────────┐
│  [←] Page Title                     │
├─────────────────────────────────────┤
│                                     │
│  Card with details       [Edit ✎]  │
│                                     │
├─────────────────────────────────────┤
│                                     │
│  Related content (history, etc.)    │
│                                     │
└─────────────────────────────────────┘
```

```tsx
<div className="max-w-2xl mx-auto space-y-6">
  <div className="flex items-center gap-3">
    <button onClick={() => router.back()} className="p-2 rounded-lg hover:bg-cream-200">
      <ArrowLeft size={20} />
    </button>
    <h1 className="text-2xl font-bold text-gray-900">{title}</h1>
  </div>
  {/* Content cards */}
</div>
```

### Multi-Step Form (New Appointment)

```
┌─────────────────────────────────────┐
│  [←] ახალი ჯავშანი                 │
├─────────────────────────────────────┤
│  ① ② ③ ④  Step Indicator           │
├─────────────────────────────────────┤
│                                     │
│  Step Content                       │
│                                     │
│  [Back]              [Next]         │
└─────────────────────────────────────┘
```

Step indicator uses numbered circles with active/completed/pending states:
- Completed: `bg-primary-500 text-white` + Check icon
- Active: `bg-primary-100 text-primary-700 ring-2 ring-primary-500`
- Pending: `bg-cream-200 text-gray-400`

---

## Card Patterns

### Standard Card

```tsx
<div className="bg-white rounded-xl border border-cream-200 p-6">
  {/* content */}
</div>
```

### Card with Sections (dividers)

```tsx
<div className="bg-white rounded-xl border border-cream-200 divide-y divide-cream-100">
  {items.map(item => (
    <div key={item.id} className="p-4">
      {/* item content */}
    </div>
  ))}
</div>
```

### Info Block (inside cards)

```tsx
<div className="p-3 bg-cream-50 rounded-lg">
  <p className="text-xs text-gray-400 mb-1">Label</p>
  <p className="font-medium text-gray-900">Value</p>
</div>
```

---

## Navigation

### Sidebar Items

5 items, each with icon + label:

| Route | Label | Icon |
|-------|-------|------|
| `/` | კალენდარი | `Calendar` |
| `/appointments` | ჯავშნები | `ClipboardList` |
| `/clients` | კლიენტები | `Users` |
| `/services` | სერვისები | `Scissors` |
| `/settings` | პარამეტრები | `Settings` |

### Active Detection

```typescript
const isActive = item.href === '/'
  ? pathname === '/'
  : pathname.startsWith(item.href);
```

Exact match for home (`/`), prefix match for all others.

---

## Toast Notifications

`react-hot-toast` with `position="top-right"`.

```typescript
toast.success(ka.common.success);
toast.error(ka.common.error);
toast.success('სერვისი განახლდა');  // Custom messages also OK
```

Duration: 3000ms. Classname: `text-sm`.
