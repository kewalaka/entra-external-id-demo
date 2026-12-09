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

@description('Google OAuth client id. Leave empty to keep the current site setting.')
@secure()
param googleClientId string = ''

@description('Google OAuth client secret. Leave empty to keep the current site setting.')
@secure()
param googleClientSecret string = ''

@description('Microsoft application (client) ID. Leave empty to keep the current site setting.')
@secure()
param microsoftClientId string = ''

@description('Microsoft client secret. Leave empty to keep the current site setting.')
@secure()
param microsoftClientSecret string = ''

@description('Entra External ID application (client) ID. Leave empty to keep the current site setting.')
@secure()
param externalIdClientId string = ''

@description('Entra External ID client secret. Leave empty to keep the current site setting.')
@secure()
param externalIdClientSecret string = ''

@description('Entra External ID v2.0 authority. Leave empty to keep the current site setting.')
@secure()
param externalIdAuthority string = ''

@description('Entra External ID user flow name. Written only when the other External ID values are set.')
param externalIdUserFlow string = ''

@description('Comma-separated email domains allowed to sign up. Leave empty to keep the current site setting.')
param allowedEmailDomains string = ''

var googleSettings = empty(googleClientId) || empty(googleClientSecret) ? {} : {
  GoogleClientId: googleClientId
  GoogleClientSecret: googleClientSecret
}
var microsoftSettings = empty(microsoftClientId) || empty(microsoftClientSecret) ? {} : {
  MicrosoftClientId: microsoftClientId
  MicrosoftClientSecret: microsoftClientSecret
}
var externalIdSettings = empty(externalIdClientId) || empty(externalIdClientSecret) || empty(externalIdAuthority) ? {} : {
  ExternalIdClientId: externalIdClientId
  ExternalIdClientSecret: externalIdClientSecret
  ExternalIdAuthority: externalIdAuthority
  ExternalIdUserFlow: externalIdUserFlow
}
var domainSettings = empty(allowedEmailDomains) ? {} : {
  AllowedEmailDomains: allowedEmailDomains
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
        properties: union(union(union(union({
          PublicBaseUrl: 'https://${appName}.azurewebsites.net'
          AllowedRedirectOrigins: 'https://${appName}.azurewebsites.net'
        }, googleSettings), microsoftSettings), externalIdSettings), domainSettings)
      }
    ]
  }
}

output siteName string = site.outputs.name
output siteUrl string = 'https://${site.outputs.defaultHostname}/'
output googleRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-google'
output microsoftRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-microsoft'
output externalIdRedirectUri string = 'https://${site.outputs.defaultHostname}/signin-externalid'
