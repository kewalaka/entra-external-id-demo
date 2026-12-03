targetScope = 'resourceGroup'

@description('Globally unique App Service name.')
param appName string

@description('Azure region. Defaults to the resource group.')
param location string = resourceGroup().location

@description('Windows plan size. B1 is enough for this sample.')
@allowed(['B1', 'S1', 'P1v3'])
param skuName string = 'B1'

@description('Google OAuth client id. Register the redirect URI printed by this deployment.')
@secure()
param googleClientId string = ''

@description('Google OAuth client secret.')
@secure()
param googleClientSecret string = ''

@description('Application (client) ID of the app registration in the external tenant.')
@secure()
param externalIdClientId string = ''

@description('Client secret for that app registration.')
@secure()
param externalIdClientSecret string = ''

@description('External ID authority, for example https://contoso.ciamlogin.com/{tenantId}/v2.0')
param externalIdAuthority string = ''

@description('Optional user-flow name passed as the p parameter. Leave empty when the app is associated with one flow.')
param externalIdUserFlow string = ''

var skuTier = skuName == 'B1' ? 'Basic' : (startsWith(skuName, 'P') ? 'PremiumV3' : 'Standard')

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: '${appName}-plan'
  location: location
  sku: {
    name: skuName
    tier: skuTier
    capacity: 1
  }
  properties: {
    reserved: false
  }
}

resource site 'Microsoft.Web/sites@2023-12-01' = {
  name: appName
  location: location
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      netFrameworkVersion: 'v4.8'
      alwaysOn: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      use32BitWorkerProcess: false
      http20Enabled: true
      metadata: [
        {
          name: 'CURRENT_STACK'
          value: 'dotnet'
        }
      ]
      appSettings: [
        {
          name: 'GoogleClientId'
          value: googleClientId
        }
        {
          name: 'GoogleClientSecret'
          value: googleClientSecret
        }
        {
          name: 'AllowedRedirectOrigins'
          value: 'https://${appName}.azurewebsites.net'
        }
        {
          name: 'PublicBaseUrl'
          value: 'https://${appName}.azurewebsites.net'
        }
        {
          name: 'ExternalIdClientId'
          value: externalIdClientId
        }
        {
          name: 'ExternalIdClientSecret'
          value: externalIdClientSecret
        }
        {
          name: 'ExternalIdAuthority'
          value: externalIdAuthority
        }
        {
          name: 'ExternalIdUserFlow'
          value: externalIdUserFlow
        }
      ]
    }
  }
}

output siteUrl string = 'https://${site.properties.defaultHostName}/'
output googleRedirectUri string = 'https://${site.properties.defaultHostName}/signin-google'
output externalIdRedirectUri string = 'https://${site.properties.defaultHostName}/signin-externalid'
output allowedRedirectOrigin string = 'https://${site.properties.defaultHostName}'
