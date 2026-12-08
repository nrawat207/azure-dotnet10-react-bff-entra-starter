# Architecture overview

## Request and trust boundaries

```mermaid
flowchart LR
    Browser([Browser / React]) -->|HTTPS + HttpOnly cookie| BFF[ASP.NET Core BFF]
    BFF <-->|OIDC authorization code| Entra[Microsoft Entra ID]
    BFF -->|Authenticated YARP route| API[Customer-provided API]
    BFF -->|User-assigned managed identity| KV[Key Vault]
    BFF -->|User-assigned managed identity / AcrPull| ACR[Azure Container Registry]
    ACA[Azure Container Apps] -->|Logs| LAW[Log Analytics]
```

1. The browser navigates to `/bff/login`; ASP.NET Core performs the OIDC authorization-code flow.
2. The BFF stores the authenticated session in a secure, HttpOnly cookie. OAuth tokens are not returned to React or stored in browser storage.
3. React uses same-origin `/bff/*` and `/api/*` requests with `credentials: 'same-origin'`.
4. Cookie-authenticated mutating BFF endpoints require an antiforgery token in `X-CSRF-TOKEN`.
5. YARP protects `/api/*` with the `SignedIn` policy. A downstream API, API-specific authorization policy, and any token-exchange/forwarding strategy must be supplied by the implementer.

## Deployment boundary

`infra/main.bicep` provisions a Container Apps environment, Log Analytics workspace, Key Vault, user-assigned managed identity, and Container App. The existing ACR must be in the same resource group; the BFF identity receives `AcrPull` on that registry and `Key Vault Secrets User` on the vault. Container Apps has external HTTPS ingress.

Not included: Entra app registration, downstream APIs, database, private networking, Blob Storage/Data Protection persistence, Application Insights, alert rules, and private endpoints. Key Vault and the registry are public Azure services with their own Azure access controls; the Bicep does not create private endpoints.

## Configuration and extension points

- Entra client settings use `AzureAd:*` configuration keys. Use .NET User Secrets locally; Azure receives the secret through a Key Vault reference.
- `ReverseProxy` routes and destinations are configured in `src/backend/Starter.Bff/appsettings.json`. Replace the sample `https://localhost:7443/` target before using `/api/sample/*` outside the local machine.
- Keep route matching explicit. Add per-route authorization and downstream identity/token configuration before connecting production APIs.
- The default maximum replica count is one because the sample does not persist Data Protection keys. Persist a shared key ring before scaling beyond one replica or expecting cookies to survive container replacement.
- Health probes use the anonymous `/health/live` endpoint. Add a separate readiness check when a real downstream dependency is introduced.

## Operational decisions

- **Container Apps instead of AKS:** this starter needs one web workload and does not justify operating a Kubernetes control plane. Revisit when the client's workload requires Kubernetes-specific scheduling or platform controls.
- **Same-origin BFF:** removes OAuth token handling from browser code and avoids an independent SPA/API CORS boundary.
- **Bicep modules:** resource concerns are separated so names, region, scale, image, and identity inputs can be reviewed and parameterized.
- **Public ingress:** enabled for the starter's browser access. Add VNet integration/private endpoints only when the client's network and downstream services require them.
