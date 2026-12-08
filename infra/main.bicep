targetScope = 'resourceGroup'

@description('Short unique workload/environment prefix, e.g. acme-dev')
@minLength(3)
@maxLength(18)
param namePrefix string

param location string = resourceGroup().location

@minLength(2)
@maxLength(8)
param environment string = 'dev'

param containerImage string

@description('Name of an Azure Container Registry in the same resource group.')
param containerRegistryName string

@description('Container Registry login server, for example contoso.azurecr.io.')
param containerRegistryServer string

@description('Sample YARP destination; configure this when a downstream API is available.')
param downstreamApiBaseUrl string = 'https://localhost:7443/'

param containerPort int = 8080
@description('Container CPU allocation in cores.')
@allowed([
  '0.25'
  '0.5'
  '0.75'
  '1'
  '1.25'
  '1.5'
  '1.75'
  '2'
])
param cpu string = '0.5'

param memory string = '1Gi'

param minReplicas int = 0
param maxReplicas int = 1

param enablePurgeProtection bool = true

param entraTenantId string
param entraClientId string

@secure()
param entraClientSecret string

var baseName = '${namePrefix}-${environment}'
var vaultNamePrefix = take(replace('${namePrefix}${environment}', '-', ''), 8)
var vaultName = '${vaultNamePrefix}${uniqueString(resourceGroup().id)}'

module logs './modules/log-analytics.bicep' = {
  name: 'logs-${uniqueString(resourceGroup().id)}'
  params: {
    name: '${baseName}-logs'
    location: location
  }
}

module env './modules/container-environment.bicep' = {
  name: 'aca-env-${uniqueString(resourceGroup().id)}'
  params: {
    name: '${baseName}-env'
    location: location
    logAnalyticsCustomerId: logs.outputs.customerId
    logAnalyticsSharedKey: logs.outputs.sharedKey
  }
}

module vault './modules/key-vault.bicep' = {
  name: 'kv-${uniqueString(resourceGroup().id)}'
  params: {
    name: vaultName
    location: location
    entraClientSecret: entraClientSecret
    enablePurgeProtection: enablePurgeProtection
  }
}

module app './modules/container-app.bicep' = {
  name: 'bff-${uniqueString(resourceGroup().id)}'
  params: {
    name: '${baseName}-bff'
    location: location
    environmentId: env.outputs.environmentId
    image: containerImage
    targetPort: containerPort
    cpu: cpu
    memory: memory
    minReplicas: minReplicas
    maxReplicas: maxReplicas
    keyVaultSecretUri: vault.outputs.secretUri
    keyVaultId: vault.outputs.id
    entraTenantId: entraTenantId
    entraClientId: entraClientId
    containerRegistryName: containerRegistryName
    containerRegistryServer: containerRegistryServer
    downstreamApiBaseUrl: downstreamApiBaseUrl
  }
}

output appUrl string = 'https://${app.outputs.fqdn}'
output keyVaultName string = vault.outputs.name
