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

@description('Google OAuth client id. Register the redirect URI this deployment prints.')
@secure()
param googleClientId string

@description('Google OAuth client secret.')
@secure()
param googleClientSecret string

module plan 'br/public:avm/res/web/serverfarm:0.7.1' = {
  name: 'serverfarm'
  params: {
    name: '${appName}-plan'
    location: location
    kind: 'app'
    reserved: false
    skuName: skuName
    skuCapacity: 1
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
        retainCurrentAppSettings: false
        properties: {
          GoogleClientId: googleClientId
          GoogleClientSecret: googleClientSecret
          AllowedRedirectOrigins: 'https://${appName}.azurewebsites.net'
        }
      }
    ]
  }
}

output siteName string = site.outputs.name
output siteUrl string = 'https://${site.outputs.defaultHostname}/'
output googleRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-google'
