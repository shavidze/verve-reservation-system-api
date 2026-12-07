# Component Specifications

ყველა UI კომპონენტის API, ვარიანტები და გამოყენების წესები.

---

## Button

**File:** `~/components/ui/Button.tsx`
**Import:** `import { Button } from '~/components/ui/Button';`

### Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `variant` | `'primary' \| 'secondary' \| 'outline' \| 'ghost' \| 'danger'` | `'primary'` | Visual style |
| `size` | `'sm' \| 'md' \| 'lg'` | `'md'` | Size preset |
| `isLoading` | `boolean` | `false` | Shows spinner, disables button |
| `children` | `ReactNode` | — | Button content |
| `...props` | `ButtonHTMLAttributes` | — | Native button props |

### Variants

| Variant | Appearance | Usage |
|---------|-----------|-------|
| `primary` | Brown bg, white text | Main actions (Save, Confirm, Next) |
| `secondary` | Cream bg, brown text | Secondary actions |
| `outline` | Brown border, brown text | Cancel, Back buttons |
| `ghost` | No border, brown text on hover | Tertiary actions (Today button) |
| `danger` | Red bg, white text | Destructive actions (Cancel appointment) |

### Usage

```tsx
// Primary action
<Button onClick={handleSave}>
  {ka.common.save}
</Button>

// With icon
<Button onClick={openNew}>
  <Plus size={16} />
  {ka.common.add}
</Button>

// Loading state
<Button type="submit" isLoading={submitting}>
  {ka.common.save}
</Button>

// Outline cancel
<Button variant="outline" onClick={onCancel}>
  {ka.common.cancel}
</Button>

// Button pair (common pattern)
<div className="flex gap-2 pt-2">
  <Button variant="outline" onClick={onCancel} className="flex-1">
    {ka.common.cancel}
  </Button>
  <Button type="submit" isLoading={submitting} className="flex-1">
    {ka.common.save}
  </Button>
</div>
```

### Notes
- Default `type` is `"button"` (not `"submit"`) — set `type="submit"` explicitly in forms
- `isLoading` automatically disables the button and shows `Loader2` spinner

---

## Input

**File:** `~/components/ui/Input.tsx`
**Import:** `import { Input } from '~/components/ui/Input';`

### Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `label` | `string` | — | Label text above input |
| `error` | `string` | — | Error message below input |
| `...props` | `InputHTMLAttributes` | — | Native input props |

### Usage

```tsx
<Input
  label={ka.client.firstName}
  value={form.firstName}
  onChange={(e) => setForm({ ...form, firstName: e.target.value })}
  required
/>

// Number input
<Input
  label={`${ka.service.duration} (${ka.service.minutes})`}
  type="number"
  value={form.duration}
  onChange={(e) => setForm({ ...form, duration: e.target.value })}
/>

// With error
<Input
  label={ka.client.phone}
  value={phone}
  error="არასწორი ნომერი"
/>
```

### Styling
- Cream border (`border-cream-300`), primary focus ring
- Error state: red border and red focus ring
- Disabled: cream background, not-allowed cursor

---

## Textarea

**File:** `~/components/ui/Textarea.tsx`
**Import:** `import { Textarea } from '~/components/ui/Textarea';`

Same API as Input but renders `<textarea>`. Default `rows={3}`.

```tsx
<Textarea
  label={ka.client.notes}
  value={form.notes}
  onChange={(e) => setForm({ ...form, notes: e.target.value })}
/>
```

---

## Select

**File:** `~/components/ui/Select.tsx`
**Import:** `import { Select } from '~/components/ui/Select';`

### Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `label` | `string` | — | Label text |
| `error` | `string` | — | Error message |
| `options` | `{ value: string; label: string }[]` | — | Dropdown options |
| `placeholder` | `string` | — | Disabled placeholder option |
| `...props` | `SelectHTMLAttributes` | — | Native select props |

---

## Modal

**File:** `~/components/ui/Modal.tsx`
**Import:** `import { Modal } from '~/components/ui/Modal';`

Draggable dialog built on native `<dialog>` element with `showModal()`.

### Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `isOpen` | `boolean` | — | Controls visibility |
| `onClose` | `() => void` | — | Called on close (X button, Escape, backdrop) |
| `title` | `string` | — | Title in drag handle bar |
| `children` | `ReactNode` | — | Modal content |
| `className` | `string` | — | Additional dialog classes |

### Behavior

- **Centering:** `m-auto` on the `<dialog>` element for viewport centering
- **Draggable:** Title bar area supports pointer drag (grip icon + title)
- **Backdrop:** Semi-transparent black (`backdrop:bg-black/50`)
- **Close:** X button, `Escape` key, or backdrop click (native dialog behavior)
- **Reset:** Position resets to center when reopened

### Usage

```tsx
const [showModal, setShowModal] = useState(false);

<Modal
  isOpen={showModal}
  onClose={() => setShowModal(false)}
  title="Modal Title"
>
  <form onSubmit={handleSubmit} className="space-y-4">
    {/* Form fields */}
    <div className="flex gap-2 pt-2">
      <Button variant="outline" onClick={() => setShowModal(false)} className="flex-1">
        {ka.common.cancel}
      </Button>
      <Button type="submit" isLoading={submitting} className="flex-1">
        {ka.common.save}
      </Button>
    </div>
  </form>
</Modal>
```

### Modal Pattern (Edit Flow)

Standard pattern used in Services and Clients pages:

```tsx
const [showModal, setShowModal] = useState(false);
const [editing, setEditing] = useState<Item | null>(null);
const [form, setForm] = useState({ name: '' });

const openEdit = (item: Item) => {
  setEditing(item);
  setForm({ name: item.name });
  setShowModal(true);
};

const openNew = () => {
  setEditing(null);
  setForm({ name: '' });
  setShowModal(true);
};
```

---

## ConfirmDialog

**File:** `~/components/ui/ConfirmDialog.tsx`
**Import:** `import { ConfirmDialog } from '~/components/ui/ConfirmDialog';`

Confirmation dialog (Alert Dialog pattern) for destructive or irreversible actions.

### Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `isOpen` | `boolean` | — | Controls visibility |
| `onClose` | `() => void` | — | Called on dismiss |
| `onConfirm` | `() => void` | — | Called on confirm |
| `title` | `string` | `ka.common.areYouSure` | Dialog title |
| `description` | `string` | — | Explanatory text |
| `confirmLabel` | `string` | `ka.common.confirm` | Confirm button text |
| `cancelLabel` | `string` | `ka.common.cancel` | Cancel button text |
| `variant` | `'danger' \| 'warning'` | `'danger'` | Visual severity |
| `isLoading` | `boolean` | `false` | Loading state on confirm button |

### Behavior

- Non-draggable (unlike Modal) — always centered
- Smaller max-width (`max-w-sm`) than Modal
- Icon: `AlertTriangle` in colored circle
- Text-centered layout

### Usage

```tsx
const [confirmAction, setConfirmAction] = useState<string | null>(null);

// Trigger
<Button variant="danger" onClick={() => setConfirmAction('cancel')}>
  {ka.appointment.cancel}
</Button>

// Dialog
<ConfirmDialog
  isOpen={confirmAction === 'cancel'}
  onClose={() => setConfirmAction(null)}
  onConfirm={() => handleCancel()}
  title={ka.confirmDialog.cancelAppointment}
  description={ka.confirmDialog.cancelAppointmentDesc}
  confirmLabel={ka.appointment.cancel}
  variant="danger"
  isLoading={loading}
/>
```

### When to Use

- Cancelling appointments
- Marking no-show
- Deleting records
- Any action that cannot be easily undone

---

## StatusBadge

**File:** `~/components/ui/Badge.tsx`
**Import:** `import { StatusBadge } from '~/components/ui/Badge';`

### Props

| Prop | Type | Description |
|------|------|-------------|
| `status` | `string` | One of: `SCHEDULED`, `COMPLETED`, `CANCELLED`, `NO_SHOW` |
| `className` | `string` | Additional classes |

### Rendering

Pill-shaped badge with status-specific colors. Label auto-translated via `ka.status`.

```tsx
<StatusBadge status={appointment.status} />
// Renders: <span class="bg-blue-100 text-blue-700 ...">დაგეგმილი</span>
```

---

## Layout Components

### Sidebar

**File:** `~/components/layout/Sidebar.tsx`

- Visible `md:` and above (`hidden md:flex md:w-60 lg:w-64`)
- 5 nav items: Calendar, Appointments, Clients, Services, Settings
- Active state: `bg-primary-50 text-primary-700`
- Inactive: `text-gray-600 hover:bg-cream-100`

### Header

**File:** `~/components/layout/Header.tsx`

- Fixed height: `h-14`
- Shows app name on mobile (hidden on desktop where Sidebar has it)
- Online/offline status indicator (green/red pill)

### MobileNav

**File:** `~/components/layout/MobileNav.tsx`

- Fixed bottom: `fixed bottom-0 left-0 right-0 z-50`
- Hidden on desktop: `md:hidden`
- 5 icon+label nav items
- Active: `text-primary-600`, Inactive: `text-gray-400`

---

## CalendarView

**File:** `~/components/calendar/CalendarView.tsx`

Day-view calendar with date navigation and appointment list.

### Structure

1. **Date nav:** `← [Date] → [Today]` + "New Appointment" button
2. **Appointment list:** Time | Color bar | Client name + Service | Duration + Status badge

### Color Bars (by status)

| Status | Color |
|--------|-------|
| SCHEDULED | `bg-blue-400` |
| COMPLETED | `bg-green-400` |
| CANCELLED | `bg-gray-300` |
| NO_SHOW | `bg-red-400` |
