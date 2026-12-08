# Frontend tests

Run from the repository root:

```powershell
cd src\frontend\starter-web
npm ci
npm test
```

Vitest tests cover unauthenticated session handling and the logout antiforgery request/error path. Add focused tests when changing BFF client behavior.
