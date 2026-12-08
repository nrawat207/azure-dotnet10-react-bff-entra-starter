# Backend tests

Run integration tests from the repository root:

```powershell
dotnet test tests\backend\Starter.Bff.Tests\Starter.Bff.Tests.csproj
```

The test host uses a test authentication handler and an unreachable downstream URL; it never contacts Entra or an external API. Tests cover anonymous access to protected BFF/proxy routes, antiforgery rejection, proxy forwarding, and safe local login return paths. Add cases with any new auth, authorization, proxy, or error-handling behavior.
