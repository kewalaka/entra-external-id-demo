using 'main.bicep'

param appName = readEnvironmentVariable('APP_NAME')
param location = readEnvironmentVariable('LOCATION', 'australiaeast')
param skuName = readEnvironmentVariable('SKU_NAME', 'B1')
param googleClientId = readEnvironmentVariable('GOOGLE_CLIENT_ID')
param googleClientSecret = readEnvironmentVariable('GOOGLE_CLIENT_SECRET')
