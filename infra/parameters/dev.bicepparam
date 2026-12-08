using '../main.bicep'
param namePrefix = 'azstarter'
param environment = 'dev'
param location = 'centralindia'
param containerImage = readEnvironmentVariable('CONTAINER_IMAGE')
param containerRegistryName = readEnvironmentVariable('CONTAINER_REGISTRY_NAME')
param containerRegistryServer = readEnvironmentVariable('CONTAINER_REGISTRY_SERVER')
param downstreamApiBaseUrl = readEnvironmentVariable('DOWNSTREAM_API_URL', 'https://localhost:7443/')
param enablePurgeProtection = false
param entraTenantId = readEnvironmentVariable('ENTRA_TENANT_ID')
param entraClientId = readEnvironmentVariable('ENTRA_CLIENT_ID')
param entraClientSecret = readEnvironmentVariable('ENTRA_CLIENT_SECRET')
