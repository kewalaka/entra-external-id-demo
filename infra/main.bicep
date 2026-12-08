targetScope = 'resourceGroup'

@description('Globally unique App Service name.')
param appName string

@description('Azure region. Defaults to the resource group.')
param location string = resourceGroup().location

@description('Windows plan size. B1 is enough for this sample. Capacity is fixed at one worker.')
@allowed([
  'B1'
  'S1'
  'P1v3'
])
param skuName string = 'B1'

@description('Deployment environment. Sandbox is the sample environment.')
param environment string = 'sandbox'

@description('Google OAuth client id. Register the redirect URI this deployment prints. An empty value is stored as a placeholder.')
@secure()
param googleClientId string

@description('Google OAuth client secret. An empty value is stored as a placeholder.')
@secure()
param googleClientSecret string

@description('Microsoft application (client) ID. Leave empty to keep the current site setting.')
@secure()
param microsoftClientId string = ''

@description('Microsoft client secret. Leave empty to keep the current site setting.')
@secure()
param microsoftClientSecret string = ''

var googleClientIdValue = empty(googleClientId) ? 'placeholder-google-client-id' : googleClientId
var googleClientSecretValue = empty(googleClientSecret) ? 'placeholder-google-client-secret' : googleClientSecret
var microsoftSettings = empty(microsoftClientId) || empty(microsoftClientSecret) ? {} : {
  MicrosoftClientId: microsoftClientId
  MicrosoftClientSecret: microsoftClientSecret
}
var resourceTags = {
  environment: environment
}

module plan 'br/public:avm/res/web/serverfarm:0.7.1' = {
  name: 'serverfarm'
  params: {
    name: '${appName}-plan'
    location: location
    kind: 'app'
    reserved: false
    skuName: skuName
    skuCapacity: 1
    tags: resourceTags
    enableTelemetry: false
  }
}

module site 'br/public:avm/res/web/site:0.24.1' = {
  name: 'site'
  params: {
    name: appName
    location: location
    kind: 'app'
    serverFarmResourceId: plan.outputs.resourceId
    httpsOnly: true
    tags: resourceTags
    enableTelemetry: false
    configs: [
      {
        name: 'web'
        properties: {
          alwaysOn: true
          ftpsState: 'Disabled'
          minTlsVersion: '1.2'
          netFrameworkVersion: 'v4.8'
          use32BitWorkerProcess: false
          http20Enabled: true
        }
      }
      {
        name: 'metadata'
        properties: {
          CURRENT_STACK: 'dotnet'
        }
      }
      {
        name: 'appsettings'
        retainCurrentAppSettings: true
        properties: union({
          GoogleClientId: googleClientIdValue
          GoogleClientSecret: googleClientSecretValue
          PublicBaseUrl: 'https://${appName}.azurewebsites.net'
          AllowedRedirectOrigins: 'https://${appName}.azurewebsites.net'
        }, microsoftSettings)
      }
    ]
  }
}

output siteName string = site.outputs.name
output siteUrl string = 'https://${site.outputs.defaultHostname}/'
output googleRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-google'
output microsoftRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-microsoft'
