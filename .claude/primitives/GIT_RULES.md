# Git Rules - TLine Reservation Backend

## Branch Strategy

- `master` - მთავარი branch
- Feature branches: `feature/{description}` (e.g., `feature/sms-scheduler`)
- Bugfix branches: `fix/{description}` (e.g., `fix/appointment-conflict`)

## Commit Message Format

```
type: short description

Optional longer description
```

### Types

- `feat:` - ახალი ფუნქციონალი
- `fix:` - ბაგის გამოსწორება
- `refactor:` - კოდის რეფაქტორინგ (არა ახლის ფუნქციონალი)
- `docs:` - დოკუმენტაცია
- `style:` - ფორმატირება (არა ახლის კოდის ლოგიკა)
- `test:` - ტესტები
- `chore:` - build, config, dependencies
- `sql:` - SQL scripts (tables, SPs, seeds)

### მაგალითები

```
feat: add appointment calendar endpoint
fix: resolve time conflict detection for same-day appointments
sql: add GetAppointmentsByDateRange stored procedure
refactor: extract phone validation to shared method
docs: update API documentation for SMS endpoints
```

## წესები

1. **English commits** - commit messages ინგლისურად
2. **Lowercase** - type და description lowercase
3. **No period** - არა წერტილი ბოლოს
4. **Imperative mood** - "add feature" არა "added feature"
5. **Short description** - 50 სიმბოლომდე
6. **Atomic commits** - ერთი ცვლილება = ერთი commit
7. **No generated files** - არა დაკომიტო obj/, bin/, .vs/
8. **SQL separately** - SQL scripts ცალკე commit-ით `sql:` prefix-ით

## როდის გამოვიყენო?

როცა commit-ს აკეთებ ან branch-ს ქმნი.
