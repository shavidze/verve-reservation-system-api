---
paths:
  - "src/**/*.cs"
  - "seeds/**"
---

# Georgian user-facing text

The product is Georgian. Everything an end user or client can see is Georgian; code is English.

Georgian:
- Exception messages (`ValidationException`, `NotFoundException`, `ConflictException`, ...):
  "სახელი სავალდებულოა", "კლიენტი ვერ მოიძებნა (ID: 5)", "არჩეულ დროს უკვე არსებობს ჯავშანი".
- Success messages: `OkResponse(true, "კლიენტი წაიშალა")`.
- SMS / push templates and seeded settings.

English:
- Class, method, variable and route names; comments; commit messages; documentation in `.claude/`.

Common terms for messages: client "კლიენტი", service "სერვისი", appointment "ჯავშანი",
specialist "სპეციალისტი", reminder "შეხსენება", setting "პარამეტრი", phone "ტელეფონი",
first name "სახელი", last name "გვარი", duration "ხანგრძლივობა", price "ფასი", status "სტატუსი",
date "თარიღი", time "დრო". Standard phrases: "ვერ მოიძებნა" (not found), "სავალდებულოა" (required),
"უკვე არსებობს" (already exists), "ვალიდაციის შეცდომა", "სერვერის შეცდომა".

Files are UTF-8. Text columns that hold Georgian are `nvarchar` (EF's default for `string`).
