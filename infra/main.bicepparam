using 'main.bicep'

param appName = readEnvironmentVariable('APP_NAME')
param location = readEnvironmentVariable('LOCATION', 'australiaeast')
param skuName = readEnvironmentVariable('SKU_NAME', 'B1')
param environment = readEnvironmentVariable('ENVIRONMENT', 'sandbox')
param googleClientId = readEnvironmentVariable('GOOGLE_CLIENT_ID', 'placeholder-google-client-id')
param googleClientSecret = readEnvironmentVariable('GOOGLE_CLIENT_SECRET', 'placeholder-google-client-secret')
param microsoftClientId = readEnvironmentVariable('MICROSOFT_CLIENT_ID', '')
param microsoftClientSecret = readEnvironmentVariable('MICROSOFT_CLIENT_SECRET', '')
