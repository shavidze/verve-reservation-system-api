---
paths:
  - "src/**/*.cs"
---

# Dates and times

- Store and compare in UTC: `DateTime.UtcNow`, never `DateTime.Now`.
- Business time zone is Asia/Tbilisi. Convert with `Javshani.Common.Time.TimeZoneHelper`:
  `ToTbilisi(utc)`, `ToUtc(tbilisi)`, `TbilisiTodayStartUtc()`, `TbilisiTomorrowStartUtc()`.
  Use the IANA id `"Asia/Tbilisi"`, never `"Georgian Standard Time"` (Windows-only) or a hard-coded `+4`.
- The API returns UTC; the frontend converts for display. Values serialised from EF may lack the `Z`
  suffix; the frontend treats them as UTC.
- Anything user-facing that contains a time (SMS text, push text) must be converted to Tbilisi first:
  `TimeZoneHelper.ToTbilisi(appointment.StartTime).ToString("HH:mm")`.
- "Today" / "tomorrow" boundaries and daily schedules (background workers) are computed in Tbilisi time.
