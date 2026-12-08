# Microsoft Entra app registration

## Create the application

1. Create an app registration and add the **Web** platform (confidential client).
2. Add the local redirect URI `https://localhost:7043/signin-oidc`.
3. For Docker Compose, also add `http://localhost:8080/signin-oidc`. Entra permits HTTP redirect URIs for localhost development; do not use HTTP for a public hostname.
4. Add the deployed HTTPS redirect URI after the Container App URL is known: `https://<container-app-fqdn>/signin-oidc`.
5. If configuring front-channel logout, register `https://localhost:7043/signout-callback-oidc` and the matching deployed URI.
6. Choose supported account types, tenant restrictions, consent, and credential lifetime based on the client workload.

## Configure local credentials

The project already has a `UserSecretsId`. From `src/backend/Starter.Bff`:

```powershell
dotnet user-secrets set "AzureAd:TenantId" "<tenant-id>"
dotnet user-secrets set "AzureAd:ClientId" "<application-client-id>"
dotnet user-secrets set "AzureAd:ClientSecret" "<local-development-secret>"
```

Use a development-only credential locally. Do not commit credentials or place tokens in React, browser storage, logs, or `appsettings.json`.

## Configure Azure credentials

The Bicep deployment writes the confidential-client secret to Key Vault. The Container App's user-assigned managed identity receives `Key Vault Secrets User` and reads the secret through a Key Vault reference. Supply the secret through `ENTRA_CLIENT_SECRET` only in the deployment process environment; avoid shell history, checked-in parameter files, and pipeline output. Review credential rotation and app registration access before production.

This reference uses a client secret for the Entra confidential client; it does **not** claim passwordless Entra application authentication. Managed identity is used for Azure resource access (Key Vault and ACR).

## Authorization considerations

The starter authenticates users and exposes selected identity claims from `/bff/user`. It does not implement business role authorization or downstream token acquisition. Define app roles, group overage behavior, tenant boundaries, and per-API authorization before relying on claims for access decisions.
