# External ID using .Net 4.8

This is a .NET Framework 4.8 Web API and a page on the same site. Google signs the user in through OWIN.

Users and refresh tokens are stored in memory. A restart clears them. Build the project in Visual Studio on Windows, or on a Windows build agent.

The `external-id` branch is the next step. It adds email sign-in with Entra External ID.

## Issued tokens

The API returns its own access token and refresh token in the URL fragment. The page stores both in `sessionStorage`. The page sends the access token as `Authorization: Bearer`. This is not a recommended design pattern. [docs/issued-tokens.md](docs/issued-tokens.md) describes the risks.

The `external-id` branch still returns the API token in the URL fragment.

## Run

Restore packages, then start the `Portal` project. IIS Express uses `https://localhost:44320/`.

```powershell
nuget restore Portal.sln
msbuild src\Portal\Portal.csproj /p:Configuration=Release /p:DeployOnBuild=true /p:PublishProfile=Folder
```

The folder profile writes `artifacts\site`.

## Azure

`infra/main.bicep` deploys a Windows App Service plan and site with Azure Verified Modules. The plan module is `avm/res/web/serverfarm:0.7.1`, with `reserved` set to false and one worker. The site module is `avm/res/web/site:0.24.1`, on .NET Framework 4.8.

`.azure-pipelines/azure-pipelines.yml` and `.github/workflows/portal.yml` run the same release. In Azure DevOps, create the pipeline from that file. Azure DevOps does not load it from the repository root.

Pull requests build the site. A push to `main` continues with three steps.

1. `az stack-whatif group create` runs, and the pipeline publishes the JSON.
2. The `sandbox` environment must approve the run. `az stack group create` then updates the deployment stack. The stack detaches unmanaged resources. Deny mode is `none`. The site package can still be deployed.
3. The same environment must approve the run again. The pipeline zip-deploys the site.

In Azure DevOps, add an Approval check to the `sandbox` environment. The service connection is `portal-foundation`. `googleClientId` and `googleClientSecret` are placeholders until you set those variables. `microsoftClientId` and `microsoftClientSecret` are secret variables.

In GitHub, add required reviewers to the `sandbox` environment. The workflow signs in with OpenID Connect. Secrets are `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `MICROSOFT_CLIENT_ID`, and `MICROSOFT_CLIENT_SECRET`. `GOOGLE_CLIENT_ID` and `GOOGLE_CLIENT_SECRET` are optional. Unset secrets use the same placeholders. `MICROSOFT_CLIENT_ID` and `MICROSOFT_CLIENT_SECRET` are written to the site settings when both are set.

`infra/main.bicepparam` reads `APP_NAME`, `LOCATION`, `SKU_NAME`, `ENVIRONMENT`, `GOOGLE_CLIENT_ID`, and `GOOGLE_CLIENT_SECRET`. An empty Google value is replaced in `infra/main.bicep` and written to the site settings `GoogleClientId` and `GoogleClientSecret`. The plan and the site are tagged `environment=sandbox`. Create the resource group before the first run. This sandbox site is `pf-sandbox-1208`.
