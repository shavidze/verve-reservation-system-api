# Azure-ზე გაშვება

რას ქმნის `main.bicep` (ნაგულისხმევად):

| რესურსი | ტარიფი | დაახლ. ფასი |
|---------|--------|-------------|
| App Service Plan (Linux) | B1 | ~$13/თვე |
| Web App `javshani-api-<suffix>` | .NET 10 | შედის გეგმაში |
| SQL Server `javshani-sql-<suffix>` | — | უფასო |
| კატალოგის ბაზა `javshani-catalog` | Basic (5 DTU, 2 GB) | ~$5/თვე |
| ორგანიზაციის ბაზა `javshani-<slug>` | Basic, თითოეული | ~$5/თვე თითო |

`useElasticPool=true`: ყველა ბაზა ერთ Basic pool-ში (50 eDTU, ~$75/თვე). ღირს, როცა კლინიკები ბევრია.

SQL-ის ადმინის პაროლი და JWT საიდუმლო ავტომატურად გენერირდება და მხოლოდ App Service-ის პარამეტრებში ინახება.

## 1. ინფრასტრუქტურა (Azure Cloud Shell, Bash)

```bash
gh auth login                       # თუ რეპო ჯერ არ არის დაკლონილი
gh repo clone shavidze/verve-reservation-system-api && cd verve-reservation-system-api

az group create -n javshani -l polandcentral
az deployment group create -g javshani -f infra/main.bicep \
  -p frontendOrigins='["https://<frontend-domain>"]' \
  --query properties.outputs
```

ხელახლა გაშვება ახალ პაროლს და JWT საიდუმლოს აგენერირებს (მომხმარებლებს ხელახლა მოუწევთ შესვლა).

## 2. კოდის გაშვება (GitHub Actions)

1. Web App → Overview → **Download publish profile**.
2. GitHub → Settings → Secrets and variables → Actions:
   - secret `AZURE_WEBAPP_PUBLISH_PROFILE` = ფაილის შიგთავსი
   - variable `AZURE_WEBAPP_NAME` = `webAppName` (deployment-ის output)
3. Actions → **Deploy to Azure App Service** → Run workflow.
4. შემოწმება: `https://<webAppName>.azurewebsites.net/health` → `ok`.

## 3. ორგანიზაციის შექმნა

Web App → Development Tools → **SSH**:

```bash
cd /home/site/wwwroot
read -rs JAVSHANI_ADMIN_PASSWORD && export JAVSHANI_ADMIN_PASSWORD   # პაროლი არ ჩანს ეკრანზე
dotnet Javshani.Api.dll tenant create --slug sense --name "Dental Clinic Sense" \
  --industry dental --admin admin --seed seeds/clinic-sense.json
```

ბაზა იქმნება `Tenancy__NewDatabaseOptions`-ის მიხედვით (Basic ან pool).
