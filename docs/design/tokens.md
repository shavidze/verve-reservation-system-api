# Design Tokens

ყველა ტოკენი განსაზღვრულია `src/app/globals.css`-ში Tailwind CSS v4-ის `@theme inline` დირექტივით.

---

## Colors

### Cream — Backgrounds

თბილი, ელეგანტური ფონები. ყველგან სადაც `bg-white` არ არის, `cream` გამოიყენება.

| Token | Hex | Usage |
|-------|-----|-------|
| `cream-50` | `#faf5f0` | Page background (`body`) |
| `cream-100` | `#f5ede4` | Subtle surface (scrollbar track, skeletons) |
| `cream-200` | `#ebe0d3` | Borders, dividers, hover states |
| `cream-300` | `#ddd0bf` | Input borders, step connectors |

```html
<!-- Page background -->
<body class="bg-cream-50">

<!-- Card with cream border -->
<div class="bg-white rounded-xl border border-cream-200">

<!-- Subtle highlight area -->
<div class="p-3 bg-cream-50 rounded-lg">
```

### Primary — Warm Brown

ბრენდის მთავარი ფერი. ღილაკები, აქტიური ნავიგაცია, ლინკები.

| Token | Hex | Usage |
|-------|-----|-------|
| `primary-50` | `#faf7f5` | Active nav background |
| `primary-100` | `#f0e8e2` | Avatar/icon backgrounds |
| `primary-200` | `#e1d1c5` | — |
| `primary-300` | `#c9ad9a` | Outline button border |
| `primary-400` | `#ab8a74` | Subtitle text |
| `primary-500` | `#8b6f5c` | **Primary actions, brand color** |
| `primary-600` | `#7a5f4d` | Button hover, price text |
| `primary-700` | `#6b5040` | Logo text, active nav text |
| `primary-800` | `#5a4236` | Secondary button text |
| `primary-900` | `#4a362d` | — |
| `primary-950` | `#2d1f1a` | — |

```html
<!-- Primary button -->
<button class="bg-primary-500 text-white hover:bg-primary-600">

<!-- Brand text -->
<h1 class="text-primary-700">TLine</h1>

<!-- Icon circle -->
<div class="w-14 h-14 rounded-full bg-primary-100">
  <User class="text-primary-600" />
</div>
```

### Accent — Rose Gold

აქცენტის ფერი. ამჟამად მინიმალურად გამოიყენება, შემდგომი გაფართოებისთვის.

| Token | Hex | Usage |
|-------|-----|-------|
| `accent-50` | `#fdf2f4` | — |
| `accent-100` | `#fbe5e8` | — |
| `accent-200` | `#f7ccd1` | — |
| `accent-300` | `#f0a8af` | — |
| `accent-400` | `#e48b91` | — |
| `accent-500` | `#c97a7e` | Accent highlights |
| `accent-600` | `#b5666a` | — |
| `accent-700` | `#9a5356` | — |
| `accent-800` | `#804549` | — |
| `accent-900` | `#6c3b3e` | — |

### Status Colors

ჯავშნის სტატუსებისთვის Tailwind-ის ჩაშენებული ფერები გამოიყენება:

| Status | Background | Text | Meaning |
|--------|-----------|------|---------|
| `SCHEDULED` | `bg-blue-100` | `text-blue-700` | დაგეგმილი |
| `COMPLETED` | `bg-green-100` | `text-green-700` | შესრულებული |
| `CANCELLED` | `bg-gray-100` | `text-gray-600` | გაუქმებული |
| `NO_SHOW` | `bg-red-100` | `text-red-700` | არ გამოცხადდა |

### Semantic Colors

| Role | Classes | Usage |
|------|---------|-------|
| Success | `bg-green-100 text-green-700` | Active badges, online status |
| Danger | `bg-red-500 text-white` | Delete/cancel buttons |
| Warning | `bg-yellow-100 text-yellow-500` | Warning dialogs |
| Info | `bg-blue-100 text-blue-700` | Scheduled status |

---

## Typography

### Font Family

```css
--font-sans: 'Noto Sans Georgian', sans-serif;
```

ჩატვირთვა Next.js-ის `next/font/google`-ით:

```typescript
const notoSansGeorgian = Noto_Sans_Georgian({
  subsets: ['georgian', 'latin'],
  variable: '--font-sans',
});
```

### Type Scale

Tailwind-ის ჩაშენებული სკალა გამოიყენება:

| Class | Size | Weight | Usage |
|-------|------|--------|-------|
| `text-2xl font-bold` | 1.5rem / 700 | Page titles |
| `text-xl font-semibold` | 1.25rem / 600 | Client names, section titles |
| `text-lg font-semibold` | 1.125rem / 600 | Modal titles, subsection heads |
| `text-sm font-medium` | 0.875rem / 500 | Nav items, labels, card titles |
| `text-sm` | 0.875rem / 400 | Body text, descriptions |
| `text-xs font-medium` | 0.75rem / 500 | Badges, status labels |
| `text-xs` | 0.75rem / 400 | Helper text, timestamps |

### Text Colors

| Class | Usage |
|-------|-------|
| `text-gray-900` | Primary text (headings, names) |
| `text-gray-700` | Secondary text (labels) |
| `text-gray-600` | Body text |
| `text-gray-500` | Muted text (descriptions, timestamps) |
| `text-gray-400` | Placeholder, empty states |
| `text-primary-700` | Brand text (logo) |
| `text-primary-600` | Accent text (prices, active icons) |

---

## Spacing

Tailwind-ის default spacing scale (4px base). გამოყენებული ღირებულებები:

| Token | Value | Usage |
|-------|-------|-------|
| `gap-1` / `p-1` | 4px | Icon padding, tight gaps |
| `gap-2` / `p-2` | 8px | Button groups, mobile nav padding |
| `gap-3` / `p-3` | 12px | Card internal padding, info blocks |
| `gap-4` / `p-4` | 16px | Page padding (mobile), card padding |
| `p-6` | 24px | Card main padding, modal padding, sidebar logo area |
| `p-8` | 32px | Empty states |
| `space-y-1` | 4px | Form field internal (label → input) |
| `space-y-3` | 12px | Card content sections |
| `space-y-4` | 16px | Form fields, page sections |
| `space-y-6` | 24px | Page-level section spacing |

---

## Border Radius

| Class | Value | Usage |
|-------|-------|-------|
| `rounded` | 4px | Small inline elements (SMS status) |
| `rounded-full` | 9999px | Avatars, badges, status pills |
| `rounded-lg` | 8px | Buttons, inputs, nav items, info blocks |
| `rounded-xl` | 12px | Cards, modals, main containers |

---

## Shadows

მინიმალური shadow გამოყენება — ფლატ დიზაინი borders-ით:

| Class | Usage |
|-------|-------|
| `shadow-xl` | Modals only |
| `border border-cream-200` | Cards, containers (instead of shadows) |

---

## Transitions

| Class | Usage |
|-------|-------|
| `transition-colors` | Buttons, links, nav items, cards |
| `transition-colors duration-200` | Button component (explicit) |
| `animate-pulse` | Loading skeletons |
| `animate-spin` | Button loading spinner |

---

## Z-Index

| Value | Usage |
|-------|-------|
| `z-50` | Mobile bottom nav |
| Dialog (native) | Modals (browser-managed top layer) |

---

## Breakpoints

Tailwind defaults:

| Prefix | Min-width | Layout change |
|--------|-----------|---------------|
| (none) | 0px | Mobile-first: single column, bottom nav |
| `sm` | 640px | 2-column grids |
| `md` | 768px | Sidebar visible, bottom nav hidden |
| `lg` | 1024px | 3-column grids |
