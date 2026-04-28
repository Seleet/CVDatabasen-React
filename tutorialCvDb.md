# Tutorial: CvDb (happy path + felsökning)

Detta dokument beskriver en komplett och beprövad väg för att bygga, deploya och verifiera **CV-databasen** lokalt och i Azure.  
Det innehåller också en felsökningssektion med de exakta problem som uppstod och hur de löstes.

## 1) Målbild

Efter denna guide ska du ha:

- ett API i Azure App Service
- en Azure SQL-databas med migrationer applicerade
- CV-filer lagrade i Azure Blob Storage
- en React-frontend publicerad som static website
- fungerande upload + search end-to-end i molnet

## 2) Projektstruktur

- `CvDb.Api`: ASP.NET Core API
- `CvDb.Web`: React (Vite) frontend
- `tutorialCvDb.md`: denna guide

Viktiga backend-filer:

- `CvDb.Api/Program.cs`
- `CvDb.Api/Services/Implementations/CvService.cs`
- `CvDb.Api/Services/Implementations/LocalFileStorageService.cs`
- `CvDb.Api/Services/Implementations/AzureBlobFileStorageService.cs`
- `CvDb.Api/Data/AppDbContext.cs`
- `CvDb.Api/Migrations/*`

## 3) Vad som är klart nu (slutstatus)

- API deployat: `https://app-cvdb-mselin01.azurewebsites.net`
- SQL deployat och migrerat (tabell `CandidateCvs` finns)
- Blob Storage kopplat via Managed Identity
- React frontend deployad: `https://stcvdbmselin01.z1.web.core.windows.net/`
- CORS uppdaterat så frontend-origin tillåts i API

## 4) Happy path: steg for steg

### Steg A - Lokal utveckling

Backend:

```powershell
cd C:\dev\cvdb\CvDb.Api
dotnet run
```

Frontend:

```powershell
cd C:\dev\cvdb\CvDb.Web
npm install
npm run dev
```

### Steg B - Skapa Azure-resurser

```powershell
$rg = "rg-cvdb"
$loc = "swedencentral"
$storage = "stcvdbmselin01"
$container = "cvs"

az group create -n $rg -l $loc
az storage account create -n $storage -g $rg -l $loc --sku Standard_LRS
az storage account update -n $storage -g $rg --min-tls-version TLS1_2
az storage container create --name $container --account-name $storage --auth-mode login
```

SQL:

```powershell
$sqlServer = "sql-cvdb-mselin01"
$sqlDb = "sqldb-cvdb"
$sqlAdmin = "cvdbadmin"
$sqlPassword = "CHANGE_ME_STRONG_PASSWORD"

az sql server create -g $rg -l $loc -n $sqlServer -u $sqlAdmin -p $sqlPassword
$myIp = (Invoke-RestMethod "https://api.ipify.org")
az sql server firewall-rule create -g $rg -s $sqlServer -n "AllowMyIp" --start-ip-address $myIp --end-ip-address $myIp
az sql server firewall-rule create -g $rg -s $sqlServer -n "AllowAzureServices" --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
az sql db create -g $rg -s $sqlServer -n $sqlDb --compute-model Serverless --edition GeneralPurpose --family Gen5 --capacity 1 --min-capacity 0.5 --auto-pause-delay 60
```

App Service:

```powershell
$plan = "asp-cvdb-mselin01"
$web = "app-cvdb-mselin01"
$appLoc = "westeurope"

az appservice plan create -g $rg -n $plan -l $appLoc --is-linux --sku B1
az webapp create -g $rg -p $plan -n $web --runtime "DOTNETCORE:10.0"
az webapp identity assign -g $rg -n $web
```

### Steg C - RBAC och identity

Ge Web App MI access till blob:

```powershell
$webPrincipalId = az webapp identity show -g $rg -n $web --query principalId -o tsv
$storageScope = az storage account show -g $rg -n $storage --query id -o tsv
az role assignment create --assignee-object-id $webPrincipalId --assignee-principal-type ServicePrincipal --role "Storage Blob Data Contributor" --scope $storageScope
```

Sätt Entra admin på SQL och skapa DB-user för web app:

```powershell
$meObjectId = az ad signed-in-user show --query id -o tsv
$meUpn = az ad signed-in-user show --query userPrincipalName -o tsv

az sql server ad-admin create -g $rg -s $sqlServer -u $meUpn -i $meObjectId

sqlcmd -S "$sqlServer.database.windows.net" -d $sqlDb -G -U $meUpn -Q "
CREATE USER [$web] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [$web];
ALTER ROLE db_datawriter ADD MEMBER [$web];
"
```

### Steg D - Migrera Azure SQL

```powershell
cd C:\dev\cvdb\CvDb.Api
dotnet tool install --global dotnet-ef
dotnet ef migrations script --idempotent -o .\migrate-azure.sql
sqlcmd -S "$sqlServer.database.windows.net" -d $sqlDb -G -U $meUpn -i .\migrate-azure.sql
```

Verifiera:

```powershell
sqlcmd -S "$sqlServer.database.windows.net" -d $sqlDb -G -U $meUpn -Q "SELECT name FROM sys.tables ORDER BY name;"
```

### Steg E - App settings för API

```powershell
az webapp config appsettings set -g $rg -n $web --settings `
  "Storage__Provider=AzureBlob" `
  "Storage__AccountName=$storage" `
  "Storage__ContainerName=$container"

az webapp config connection-string set -g $rg -n $web -t SQLAzure --settings `
  DefaultConnection="Server=tcp:$sqlServer.database.windows.net,1433;Database=$sqlDb;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;"
```

### Steg F - Deploy API (viktig detalj på Windows)

Publicera:

```powershell
cd C:\dev\cvdb\CvDb.Api
dotnet clean -c Release
dotnet publish -c Release
```

Packa med `tar` (inte `Compress-Archive` i Windows PowerShell 5.1):

```powershell
$zip = "$env:TEMP\cvdb-api.zip"
if (Test-Path $zip) { Remove-Item $zip }
tar -a -c -f $zip -C ".\bin\Release\net10.0\publish" *
```

Deploy:

```powershell
az webapp deploy -g $rg -n $web --src-path $zip --type zip --restart true
```

Smoke test:

```powershell
curl.exe -i "https://app-cvdb-mselin01.azurewebsites.net/api/cv/search?skills=azure"
```

### Steg G - Deploy frontend

Bygg frontend:

```powershell
cd C:\dev\cvdb\CvDb.Web
npm run build
```

Frontend är uppdaterad att prata med:
`https://app-cvdb-mselin01.azurewebsites.net`

Aktivera static website + upload:

```powershell
az storage blob service-properties update --account-name $storage --static-website --index-document index.html --404-document index.html --auth-mode login
az storage blob upload-batch --account-name $storage --auth-mode login --destination '$web' --source .\dist --overwrite
```

Frontend URL:

```powershell
az storage account show -g $rg -n $storage --query "primaryEndpoints.web" -o tsv
```

### Steg H - Gör CV-filer nedladdningsbara från frontend

Om användaren får felet `Public access is not permitted on this storage account` när man klickar på CV-länk:

```powershell
$key = az storage account keys list -g $rg -n $storage --query "[0].value" -o tsv

az storage account update -g $rg -n $storage --allow-blob-public-access true
az storage container set-permission --account-name $storage --account-key $key --name $container --public-access blob
```

Verifiera:

```powershell
az storage container show-permission --account-name $storage --account-key $key --name $container
```

`publicAccess` ska vara `blob`.

## 5) Verifieringschecklista

API:

- `GET /api/cv/search?skills=azure` ger `200`
- `POST /api/cv/upload` returnerar `201 Created`

DB:

- tabeller finns (`CandidateCvs`, `__EFMigrationsHistory`)
- rad skapas i `CandidateCvs` efter upload

Blob:

- fil dyker upp i container `cvs`
- `FileUrl` i DB pekar på blob-URL
- CV-länk går att öppna i browsern

Frontend:

- upload funkar utan CORS-fel
- search visar resultat

## 6) Problem vi stötte på och lösningar

### Problem 1 - `404` på root URL

- **Symptom:** `https://app-cvdb-mselin01.azurewebsites.net/` gav 404.
- **Orsak:** API-app, ingen route på `/`.
- **Lösning:** testa API-endpoints direkt under `/api/...`.

### Problem 2 - `500` med `Microsoft.Data.SqlClient` saknas

- **Symptom:** `FileNotFoundException` för `Microsoft.Data.SqlClient, Version=6.0.0.0`.
- **Orsak:** felaktigt paketerad deploy + saknade runtime assemblyfiler.
- **Lösning:**
  - explicit SqlClient-referens i projektet
  - `CopyLocalLockFileAssemblies=true`
  - `dotnet clean + dotnet publish`
  - paketera med `tar` på Windows

### Problem 3 - SQL tom databas

- **Symptom:** API felar trots skapad DB.
- **Orsak:** migrationer inte applicerade i Azure SQL.
- **Lösning:** `dotnet ef migrations script --idempotent` + `sqlcmd -i migrate-azure.sql`.

### Problem 4 - Frontend `Failed to fetch`

- **Symptom:** React visade `Failed to fetch`.
- **Orsak 1:** frontend kallade `/api/...` på static site i stället för Azure API.
- **Orsak 2:** CORS tillot bara `localhost:5173`.
- **Lösning:**
  - sätt API-bas i frontend till App Service-URL
  - tillåt frontend-origin i `Program.cs` CORS-policy
  - redeploy API + frontend

### Problem 5 - RBAC-fel vid blob upload

- **Symptom:** `You do not have the required permissions...`
- **Orsak:** användaren saknade Blob Data Contributor.
- **Lösning:** tilldela rollen på storage-konto-scope och vänta kort för propagation.

### Problem 6 - CV-länkar öppnas inte

- **Symptom:** XML-fel med `Public access is not permitted on this storage account`.
- **Orsak:** storage account/container var inte satta för publik blob-läsning.
- **Lösning:** `allow-blob-public-access=true` + container permission `public-access blob`.

## 7) Drift och kostnad (skolprojekt)

- SQL: serverless (billigt för test, autopause)
- App Service: B1 (enkel testniv)
- Storage: Standard_LRS
- Städa efter labb:

```powershell
az group delete -n rg-cvdb --yes --no-wait
```

## 8) Kort sammanfattning

Lösningen är nu fullständigt deployad i Azure med:

- backend API
- Azure SQL
- Azure Blob Storage
- frontend static website

Och de kritiska fallgroparna (deploy-zip på Windows, CORS, migrationer, MI/RBAC, blob-public-access) är dokumenterade i denna fil.

