# Azure .NET 10 + React 19 + Entra BFF Starter

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React-19-61DAFB)](https://react.dev/)
[![Azure Bicep](https://img.shields.io/badge/IaC-Azure%20Bicep-0078D4)](https://learn.microsoft.com/azure/azure-resource-manager/bicep/)
[![Auth](https://img.shields.io/badge/Auth-server--side%20BFF-success)](docs/architecture/overview.md)

> **Executive summary:** This reference starter gives teams a same-origin React application with a .NET 10 Backend-for-Frontend (BFF), Microsoft Entra sign-in, and protected YARP routes. OAuth tokens remain server-side; the modular Azure deployment baseline replaces repeated auth, gateway, container, and secret-management setup with documented, reviewable building blocks.

## Business problem and outcomes

Single-page applications often handle OAuth tokens in browser code, while teams separately assemble identity, API routing, infrastructure, and deployment automation. That increases the number of security-sensitive decisions and slows down discovery and delivery.

This starter is a practical foundation for:

- B2B SaaS and internal business applications using Microsoft Entra ID.
- Modernizing a browser application that needs a server-side session and API gateway.
- Architecture discovery, security reviews, and Azure implementation engagements.
- Prototyping a service boundary before connecting production APIs and data stores.

| Business concern | Starter capability | How to measure value in a client engagement |
|---|---|---|
| Browser token exposure | OIDC and token handling stay in ASP.NET Core; React uses an HttpOnly session cookie | Confirm no OAuth tokens are persisted or returned to browser code |
| Repeated platform setup | Reusable Bicep modules, container build, local scripts, and CI pipeline | Measure time and manual steps to create a new environment |
| Risky state-changing requests | Antiforgery token required for cookie-authenticated logout | Verify all mutating BFF endpoints enforce antiforgery |
| Unclear deployment readiness | Health endpoint, deployment prerequisites, and hardening checklist | Track build, deployment, and security acceptance criteria |

These are design goals, not guaranteed savings or delivery-time claims. Estimate ROI from the customer's baseline, workload, compliance needs, and actual Azure usage.

## Architecture

```mermaid
flowchart LR
    Browser([Browser / React SPA]) -->|Same-origin HTTPS + session cookie| BFF[Azure Container Apps / .NET 10 BFF]
    BFF <-->|OIDC authorization code| Entra[Microsoft Entra ID]
    BFF -->|YARP / authenticated request| API[Customer-provided downstream API]
    BFF -->|Managed identity reads OIDC secret| KV[Azure Key Vault]
    BFF -->|Managed identity pulls image| ACR[Azure Container Registry]
    ACA[Container Apps environment] -.->|Application logs| LAW[Log Analytics]
```

The browser does not receive access or refresh tokens. ASP.NET Core owns the OIDC confidential client, cookie session, antiforgery validation, and YARP authorization boundary. See [architecture details](docs/architecture/overview.md) and [authentication setup](docs/authentication/entra-app-registration.md).

### Included and intentionally out of scope

The repository includes one BFF/SPA container, Container Apps, a Log Analytics workspace, Key Vault, a user-assigned managed identity, ACR pull authorization, Docker Compose, and an Azure Pipelines build-and-push pipeline.

It does **not** create an Entra app registration, downstream API, database, VNet/private endpoints, Blob Storage for Data Protection keys, or Application Insights resource. The YARP destination is a local placeholder until a real API is configured. Do not represent these optional production services as already provisioned.

## Cost and FinOps

There is no fixed monthly price in this template: the workload has no database, and Container Apps consumption, ACR tier, log ingestion, replica count, region, retention, and traffic materially change the bill. Use the [Azure Pricing Calculator](https://azure.microsoft.com/pricing/calculator/) with the chosen region and expected usage before quoting a client.

| Cost driver | Development lever | Production consideration |
|---|---|---|
| Container Apps compute | `minReplicas=0`, `maxReplicas=1` defaults; allow scale-to-zero | Set minimum replicas from availability targets; persist Data Protection keys before scaling out |
| Log Analytics | Keep ingestion low and review retention | Budget for ingestion and set retention to the compliance requirement |
| Container Registry | Basic tier may suit a sandbox | Select tier for throughput, geo-replication, and availability requirements |
| Key Vault | Low request volume for a starter | Include secret rotation, RBAC, soft delete, and purge-protection policy |
| Network/data services | Not provisioned here | Add only after API, database, private networking, and egress requirements are known |

## Local quick start

Prerequisites: .NET 10 SDK, Node.js 22 or later, npm, and a Microsoft Entra app registration. The app registration must include `https://localhost:7043/signin-oidc` as a Web redirect URI. See [local development](docs/development/local-development.md) and [Entra registration](docs/authentication/entra-app-registration.md).

From the repository root in PowerShell:

```powershell
.\scripts\build-frontend.ps1
cd src\backend\Starter.Bff
dotnet user-secrets set "AzureAd:TenantId" "<tenant-id>"
dotnet user-secrets set "AzureAd:ClientId" "<application-client-id>"
dotnet user-secrets set "AzureAd:ClientSecret" "<local-development-secret>"
dotnet dev-certs https --trust
dotnet run --launch-profile Starter.Bff
```

Open `https://localhost:7043`. User Secrets are already configured in the project; do not put credentials in `appsettings.json`, source control, or browser storage.

### Run tests and build

```powershell
dotnet test src\backend\Starter.sln
cd src\frontend\starter-web
npm ci
npm test
npm run build
```

The backend tests use a test-only identity and do not contact Microsoft Entra. `npm run build` compiles the React app; use `.\scripts\build-frontend.ps1` to also copy it into the BFF's `wwwroot`.

## Azure deployment

This repository does not contain `azure.yaml` and is **not** an `azd up` project. The guided Bicep deployment requires an existing ACR in the same resource group, an image pushed to it, and an Entra Web app registration. The template creates the Container App, its environment, Log Analytics, Key Vault, and managed-identity role assignments. Follow the [Azure deployment guide](docs/deployment/azure.md) for exact PowerShell commands and limitations.

The Azure Pipelines file builds/tests and pushes the image; it does not deploy infrastructure or release the app. Review [pipeline setup](pipelines/azure-pipelines.yml) before connecting a production service connection.

## Repository map

```text
src/backend/Starter.Bff/       ASP.NET Core BFF, auth, endpoints, YARP and container build
src/frontend/starter-web/      React 19 application and Vitest tests
infra/                          Parameterized Azure Bicep modules
tests/backend/                  ASP.NET Core integration tests
pipelines/                      Azure Pipelines CI and image push
scripts/                        Frontend build/copy helpers
docs/                           Architecture, authentication, local and Azure runbooks
```

## Production readiness and consulting

Before production traffic, configure a real downstream API and its authorization/token strategy, shared Data Protection keys, trusted ingress headers, allowed hosts, monitoring/alerts, secret rotation, network controls, and workload-specific availability and cost targets. The current BFF does not forward Entra access tokens to downstream APIs automatically.

Use this starter as a reviewable discovery artifact for an architecture assessment or implementation engagement. For project information and contact, visit [Narendra Rawat's GitHub profile](https://github.com/nrawat207) or open an issue in this repository.
