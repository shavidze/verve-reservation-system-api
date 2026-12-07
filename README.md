# Javshani API

ჯავშნის პლატფორმის ბექენდი (.NET 10, EF Core, SQL Server). ერთი პლატფორმა რამდენიმე ბიზნესისთვის:
ყველა ორგანიზაციას (კლინიკა, ესთეტიკის ცენტრი...) აქვს საკუთარი ბაზა, დარგის შაბლონი და ჩართვადი მოდულები.

## არქიტექტურა

- **კატალოგის ბაზა** (`ConnectionStrings:Catalog`): ორგანიზაციები, დომენები, ჩართული მოდულები.
- **ორგანიზაციის ბაზა**: `Tenancy:TenantConnectionTemplate`, სადაც `{database}` იცვლება `javshani-<slug>`-ით.
- ორგანიზაცია დგინდება `X-Tenant` header-ით, დომენით ან ქვედომენით. JWT-ში არის `tenant` claim და სხვა ორგანიზაციაში არ მუშაობს.
- დარგის შაბლონები და მოდულები: `src/Javshani.Common/Tenancy`.

## ლოკალურად გაშვება

`src/Javshani.Api/appsettings.Development.local.json` (git-ში არ შედის):

```json
{
  "ConnectionStrings": { "Catalog": "Server=localhost,1433;Database=javshani-catalog;User ID=sa;Password=...;TrustServerCertificate=True" },
  "Tenancy": { "TenantConnectionTemplate": "Server=localhost,1433;Database={database};User ID=sa;Password=...;TrustServerCertificate=True" },
  "Jwt": { "SecretKey": "მინიმუმ 32 სიმბოლო" }
}
```

ორგანიზაციის შექმნა (პაროლი გარემოს ცვლადიდან):

```bash
export JAVSHANI_ADMIN_PASSWORD='...'
dotnet run --project src/Javshani.Api -- tenant create --slug sense --name "Dental Clinic Sense" \
  --industry dental --admin admin --host sense.localhost --seed seeds/clinic-sense.json
dotnet run --project src/Javshani.Api   # API: http://localhost:5114
```

წარმოშობა: `tline-reservation-backend` (Verve), გადაკეთებული multi-tenant პლატფორმად.
