# External ID using .Net 4.8

This is a .NET Framework 4.8 Web API and a page on the same site. Google signs the user in through OWIN. This branch adds email sign-in through Entra External ID as a second provider.

Users and refresh tokens are stored in memory. A restart clears them. Build the project in Visual Studio on Windows, or on a Windows build agent.

## Issued tokens

The API returns its own access token and refresh token in the URL fragment. The page stores both in `sessionStorage`. The page sends the access token as `Authorization: Bearer`. This intentionally illustrates an issue, not a recommended design approach. [docs/issued-tokens.md](docs/issued-tokens.md) describes the risks.

## Run

Restore packages, then start the `Portal` project. IIS Express uses `https://localhost:44320/`.

```powershell
nuget restore Portal.sln
msbuild src\Portal\Portal.csproj /p:Configuration=Release /p:DeployOnBuild=true /p:PublishProfile=Folder
```

The folder profile writes `artifacts\site`.

## Azure

`infra/main.bicep` deploys a Windows App Service plan and site. The plan has `reserved` set to false and one worker. The site runs .NET Framework 4.8.

Create the resource group before the first run. Set `appName` to a unique site name. Parameters are in `infra/main.parameters.example.json`. Do not commit the secrets.

```powershell
az group create --name rg-portal-foundation --location australiaeast
az deployment group create --resource-group rg-portal-foundation --template-file infra/main.bicep --parameters infra/main.parameters.example.json
```

Zip-deploy the published folder.

```powershell
Compress-Archive -Path artifacts\site\* -DestinationPath artifacts\site.zip
az webapp deploy --resource-group rg-portal-foundation --name your-unique-name --src-path artifacts\site.zip --type zip
```

The deployment outputs `googleRedirectUri` and `externalIdRedirectUri`. Email sign-in setup is in `docs/external-id.md`.
