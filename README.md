# External ID using .Net 4.8

This is a .NET Framework 4.8 Web API and a page on the same site. Google signs the user in through OWIN.

Users and server-side refresh sessions are stored in memory. A restart clears them. Build the project in Visual Studio on Windows, or on a Windows build agent.

The `external-id` branch is the next step. It adds email sign-in with Entra External ID.

## Session cookies

After sign-in, the browser holds an HttpOnly application cookie. The page does not store portal access or refresh tokens. See [docs/issued-tokens.md](docs/issued-tokens.md) for the previous bearer-token design and what changed on the `token-security` branch.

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

Pull requests build the site. A push to `main`, or a workflow dispatch on the branch you choose, continues with three steps.

1. `az stack-whatif group create` runs, and the pipeline publishes the JSON.
2. The `sandbox` environment must approve the run. `az stack group create` then updates the deployment stack. The stack detaches unmanaged resources. Deny mode is `none`. The site package can still be deployed.
3. The same environment must approve the run again. The pipeline zip-deploys the site.

In Azure DevOps, add an Approval check to the `sandbox` environment. The service connection is `portal-foundation`. Secret variables are `googleClientId`, `googleClientSecret`, `microsoftClientId`, and `microsoftClientSecret`.