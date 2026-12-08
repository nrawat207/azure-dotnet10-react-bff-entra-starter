# Deploy to Azure Container Apps

This repository deploys the BFF/SPA container to Azure Container Apps using Bicep. It is not an `azd` project. The runbook creates the Azure infrastructure after the app image has been pushed to an existing Azure Container Registry (ACR) in the **same resource group**.

## What this deployment creates

- Container Apps managed environment and Container App with external HTTPS ingress.
- Log Analytics workspace with 30-day retention.
- Key Vault containing the Entra confidential-client secret.
- User-assigned managed identity with `Key Vault Secrets User` on the vault and `AcrPull` on the ACR.

It does not create an Entra app registration, API, database, VNet/private endpoints, Blob Storage Data Protection key ring, Application Insights, alert rules, or CI/CD service connection. The Key Vault and ACR are not private-endpoint isolated by this template.

## Prerequisites

- Azure CLI with Bicep support, a subscription, and permission to create resource groups/resources.
- Permission to create role assignments at the Key Vault and ACR scopes (for example, **Role Based Access Control Administrator**, **User Access Administrator**, or **Owner**).
- .NET 10 SDK, Node.js 22+, npm, and Docker only if building the image locally; alternatively use `az acr build`.
- An Entra Web app registration and a client secret for the confidential BFF.
- A globally unique lowercase ACR name.

## 1. Create a resource group and registry

Run in PowerShell from the repository root. Choose a unique resource group and registry name; keep the ACR in the same resource group as the Container App:

```powershell
az login
$location = "centralindia"
$resourceGroup = "rg-azstarter-dev"
$registryName = "azstarter$((Get-Random -Maximum 999999).ToString('000000'))"
az group create --name $resourceGroup --location $location
az acr create --name $registryName --resource-group $resourceGroup --sku Basic --admin-enabled false
$registryServer = az acr show --name $registryName --query loginServer --output tsv
```

For production, choose the registry tier and region based on availability, throughput, replication, and data-residency requirements. The Basic example is for a development environment.

## 2. Build and push the application image

`az acr build` builds from the repository-root context; the backend Dockerfile builds the React app and publishes the BFF:

```powershell
az acr build --registry $registryName --image starter-bff:dev --file src/backend/Starter.Bff/Dockerfile .
$env:CONTAINER_IMAGE = "$registryServer/starter-bff:dev"
```

Alternatively, build and push through the Azure Pipelines service connection described below.

## 3. Set deployment parameters and deploy

The checked-in `.bicepparam` file reads environment variables at deployment time. It contains no client secret or subscription-specific identifiers.

```powershell
$env:CONTAINER_REGISTRY_NAME = $registryName
$env:CONTAINER_REGISTRY_SERVER = $registryServer
$env:DOWNSTREAM_API_URL = "https://<reachable-api-host>/"
$env:ENTRA_TENANT_ID = "<tenant-id>"
$env:ENTRA_CLIENT_ID = "<application-client-id>"
$env:ENTRA_CLIENT_SECRET = Read-Host "Enter the Entra client secret"

try {
    $result = az deployment group create `
        --resource-group $resourceGroup `
        --template-file infra/main.bicep `
        --parameters "@infra/parameters/dev.bicepparam" | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) {
        throw "Bicep deployment failed."
    }
}
finally {
    Remove-Item Env:\ENTRA_CLIENT_SECRET -ErrorAction SilentlyContinue
}

$appUrl = $result.properties.outputs.appUrl.value
$appUrl
```

The Entra secret is entered interactively and passed to the secure Bicep parameter through the current PowerShell process environment. Do not add secret values to the parameter file, command history, pipeline logs, or source control. The `dev` parameters disable Key Vault purge protection for easier sandbox teardown; production should retain purge protection and apply the organization's recovery policy.

## 4. Finish Entra configuration and smoke test

Add these Web redirect URIs to the Entra app registration:

- `"$appUrl/signin-oidc"`
- `"$appUrl/signout-callback-oidc"` when front-channel sign-out is used.

Then open `$appUrl`, sign in, and verify the anonymous health endpoint:

```powershell
Invoke-WebRequest "$appUrl/health/live"
```

The development parameter defaults the sample YARP destination to `https://localhost:7443/`. For a deployed API, set `DOWNSTREAM_API_URL` before deployment as shown above and define the API's identity, authorization, network, timeout, and retry requirements before testing `/api/sample/*`.

## Azure Pipelines

`pipelines/azure-pipelines.yml` builds and tests the .NET and React projects, then builds and pushes the image. Configure an Azure DevOps Docker Registry service connection named by the `ACR_SERVICE_CONNECTION` pipeline variable, scoped to the intended ACR with push permission. Review the pipeline and service connection before enabling it on a protected production branch.

The pipeline intentionally has no infrastructure or production deployment stage. Add a separately approved deployment stage only after configuring environment-specific parameters, protected approvals, RBAC, and secret handling.

## Cost and scaling

The Bicep defaults to zero minimum and one maximum replica. Actual cost depends on region, active vCPU/memory time, request volume, registry tier, Log Analytics ingestion/retention, Key Vault operations, and network egress. Model these in the Azure Pricing Calculator before estimating a client workload.

One replica limits the starter's availability and scale. The app does not persist ASP.NET Core Data Protection keys; configure a shared durable key ring before scaling beyond one replica or requiring cookies to survive replica replacement. Add health/readiness probes, alerts, retention limits, and scale rules to match the workload's SLO.

## Production hardening checklist

- Persist Data Protection keys to shared durable storage and verify cookie behavior across replicas.
- Restrict ingress and configure trusted forwarded headers/allowed hosts for the chosen networking topology.
- Use private endpoints/VNet integration when required by the API or data classification.
- Configure downstream identity/token exchange and per-route authorization; this starter does not forward access tokens.
- Decide on Entra credential rotation or certificate/federated credentials where appropriate.
- Add Application Insights or OpenTelemetry, dashboards, alerts, log redaction, and incident response.
- Select replica, CPU/memory, registry, log retention, and regional settings from measured SLO and cost requirements.
- Use production Key Vault purge protection, RBAC review, and recovery procedures.

## Teardown notes

Deleting a resource group does not immediately purge a soft-deleted Key Vault. Reusing the same vault name may require recovery or purge, subject to your permissions and retention policy. Prefer a new resource-group name for repeatable disposable environments; do not disable production retention controls to simplify teardown.
