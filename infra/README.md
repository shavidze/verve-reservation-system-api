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

`main`-ში ყოველი push ავტომატურად აგზავნის API-ს Azure-ზე (`.github/workflows/deploy.yml`).
შესვლა OIDC-ით ხდება: managed identity `javshani-github` (რესურს-ჯგუფში `javshani`) ენდობა ამ რეპოს
branch-ებს federated credential-ით და აქვს მხოლოდ Website Contributor როლი Web App-ზე. GitHub-ში საიდუმლო არ ინახება.

ახალი branch-იდან deploy-ისთვის: identity → Federated credentials → დაამატეთ subject
`repo:shavidze@23502763/verve-reservation-system-api@1487181507:ref:refs/heads/<branch>`
(GitHub-ი ახლა subject-ში owner/repo ID-ებსაც აგზავნის).

შემოწმება: `https://<webAppName>.azurewebsites.net/health` → `ok`.

## 3. ორგანიზაციის შექმნა

Web App → Development Tools → **SSH**:

```bash
cd /home/site/wwwroot
read -rs JAVSHANI_ADMIN_PASSWORD && export JAVSHANI_ADMIN_PASSWORD   # პაროლი არ ჩანს ეკრანზე
dotnet Javshani.Api.dll tenant create --slug sense --name "Dental Clinic Sense" \
  --industry dental --admin admin --seed seeds/clinic-sense.json
```

დავიწყებული პაროლის შეცვლა იმავე კონსოლიდან:

```bash
cd /home/site/wwwroot
read -rs JAVSHANI_ADMIN_PASSWORD && export JAVSHANI_ADMIN_PASSWORD
dotnet Javshani.Api.dll tenant reset-password --slug sense --username admin
unset JAVSHANI_ADMIN_PASSWORD
```

ბაზა იქმნება `Tenancy__NewDatabaseOptions`-ის მიხედვით (Basic ან pool).


## 4. EHR შუამავალი (საქართველოს სერვერი)

სამინისტროს სერვისი `ehrsvc.moh.gov.ge` უცხოური IP-დან არ იხსნება, ხოლო API პოლონეთშია. ამიტომ
EHR-ის მოთხოვნები საქართველოში მდებარე პატარა VPS-ს გაივლის (Debian ან Ubuntu). შუამავალი მხოლოდ
TCP-ს ატარებს: TLS API-დან სამინისტრომდეა, ის მონაცემებს ვერ კითხულობს და არ ინახავს.

1. Web App → Settings → Properties → **Outbound IP addresses** და **Additional outbound IP addresses**.
2. VPS-ზე, root-ით: `bash ehr-relay.sh <ip1> <ip2> ...` (`infra/ehr-relay.sh`).
   პროვაიდერის firewall-ში შემომავალი TCP 443 ღია უნდა იყოს.
3. Web App → Environment variables → `Ehr__Relay` = `<VPS-ის IP>:443`.
   Bicep-ის ხელახლა გაშვებისას იგივე მნიშვნელობა გადაეცით (`-p ehrRelay=<VPS-ის IP>:443`), თორემ წაიშლება.
4. შემოწმება: EHR ჩანაწერები → კავშირი → კავშირის შემოწმება.

თუ Web App-ის IP-ები შეიცვალა (სხვა რეგიონი ან tier), მე-2 ნაბიჯი ახალი სიით გაიმეორეთ.
