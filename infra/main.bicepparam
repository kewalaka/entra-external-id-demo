using 'main.bicep'

param appName = readEnvironmentVariable('APP_NAME')
param location = readEnvironmentVariable('LOCATION', 'australiaeast')
param skuName = readEnvironmentVariable('SKU_NAME', 'B1')
param environment = readEnvironmentVariable('ENVIRONMENT', 'sandbox')
param googleClientId = readEnvironmentVariable('GOOGLE_CLIENT_ID', '')
param googleClientSecret = readEnvironmentVariable('GOOGLE_CLIENT_SECRET', '')
param microsoftClientId = readEnvironmentVariable('MICROSOFT_CLIENT_ID', '')
param microsoftClientSecret = readEnvironmentVariable('MICROSOFT_CLIENT_SECRET', '')
param externalIdClientId = readEnvironmentVariable('EXTERNAL_ID_CLIENT_ID', '')
param externalIdClientSecret = readEnvironmentVariable('EXTERNAL_ID_CLIENT_SECRET', '')
param externalIdAuthority = readEnvironmentVariable('EXTERNAL_ID_AUTHORITY', '')
param externalIdUserFlow = readEnvironmentVariable('EXTERNAL_ID_USER_FLOW', '')
