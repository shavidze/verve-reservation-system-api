---
paths:
  - "src/Javshani.Domain/**/*.cs"
  - "src/Javshani.Persistence/*DbContext.cs"
  - "src/Javshani.Persistence/Migrations/**/*.cs"
---

# Entities and schema

- Tenant entities live in `Domain/Entities/` and inherit `BaseEntity` (`Id`, `CreatedAt`, `UpdatedAt`).
  Exception: `Setting` (string `Key` PK, `Value`, `UpdatedAt`). Catalog entities (`Tenant`,
  `TenantModule`, `TenantDomain`) live in `Domain/Platform/` and belong to `CatalogDbContext`.
- Property defaults: `= string.Empty` required strings, `string?` optional, `= null!` required
  navigations, `= []` collections, enums default explicitly (`= AppointmentStatus.Scheduled`).
- Enums in `Domain/Enums/` (`AppointmentStatus`, `PaymentMethod`, `UserRole`, `ReminderType`,
  `ReminderStatus`, `DiscountType`, `Gender`), stored as strings.
- Configure in `OnModelCreating` of the right context: singular table names and DbSet names
  (`DbSet<Client> Client`), `HasConversion<string>().HasMaxLength(20)` for enums,
  `HasColumnType("decimal(10,2)")` for money, `decimal(5,2)` for rates, indexes for lookups
  (phone, codes, dates), `DeleteBehavior.Restrict` by default (cascade only for pure child rows).
- Store all `DateTime`s in UTC.
- Every model change needs a migration for the matching context (`/ef-migration`). Never edit an
  applied migration; add a new one. Migrations run automatically on every tenant database at
  startup, so they must be safe for existing data: new NOT NULL columns need a default, renames
  need `RenameColumn`, data moves need explicit SQL in the migration.
- Generic, industry-neutral naming: a new concept should make sense for an aesthetics centre and a
  dental clinic, or be behind a module.
