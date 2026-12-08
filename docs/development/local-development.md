# Local development

## Requirements

- .NET 10 SDK (the repository pins SDK `10.0.100` with feature roll-forward).
- Node.js 22+ and npm.
- An Entra Web app registration with redirect URI `https://localhost:7043/signin-oidc`.

## Run the full app with local authentication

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

Open `https://localhost:7043`. `UserSecretsId` is already set in the project. Re-run the frontend build helper after changing UI code so the BFF's `wwwroot` is refreshed.

## Vite development server

For frontend hot reload, use a second terminal:

```powershell
cd src\frontend\starter-web
npm ci
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/bff` and `/api` to `https://localhost:7043`; the browser must trust the .NET development certificate. The Entra callback returns to the BFF origin, so use `https://localhost:7043` to verify the complete sign-in and static-app flow.

The sample YARP destination `https://localhost:7443/` is deliberately not a bundled API. Requests to `/api/sample/*` require a downstream service at that address or a destination override in local configuration.

## Run with Docker Compose

Copy `.env.example` to `.env`, replace the three Entra values with a development registration, and add `http://localhost:8080/signin-oidc` as a localhost Web redirect URI:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

Open `http://localhost:8080`. Compose passes credentials from the ignored local `.env` file and builds the frontend into the BFF image. Do not use this HTTP localhost setup as a production pattern.

## Build and tests

```powershell
dotnet test src\backend\Starter.sln
cd src\frontend\starter-web
npm ci
npm test
npm run build
```

The backend integration tests cover anonymous authorization, antiforgery rejection, proxy authorization/forwarding behavior, and local login return-path validation. Vitest tests cover same-origin BFF calls and antiforgery headers.
