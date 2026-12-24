# ConfigVault.Api

Clean Architecture ASP.NET Core Web API (.NET 10) for centralized, encrypted on-premises application configuration.

## Architecture

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for full system design, Mermaid diagrams, and security controls.

- `src/ConfigVault.Domain` — Pure domain entities, enums, `ValueCrypto` (AES-256-GCM), `IpAllowListMatcher` (zero external dependencies)
- `src/ConfigVault.Application` — Use-case service interfaces & implementations (`FluentResults`), feature DTOs/requests, `FluentValidation` rules, repository & security abstractions, `AppError`
- `src/ConfigVault.Infrastructure` — EF Core SQL Server (`ConfigVaultDbContext`), per-entity configurations, migrations, repositories, `UnitOfWork`, X.509 certs, RS256 JWT, PBKDF2, TOTP, hardening scripts
- `src/ConfigVault.Api` — Thin controllers, `ApiResponse<T>` envelopes, rate limiting, security headers, correlation IDs, Swagger
- `tests/ConfigVault.Tests` — Layer-organized unit & end-to-end service tests (`Domain`, `Application`, `Infrastructure`, `Api`)

## SQL Server Connection

Configured in `src/ConfigVault.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "ConfigVaultDb": "Server=localhost;Database=ConfigVault;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
}
```

## Run Locally

```powershell
dotnet run --project src/ConfigVault.Api/ConfigVault.Api.csproj
```

On first run in `Development`:
1. EF Core applies database migrations to `localhost` database `ConfigVault`.
2. Creates DPAPI-protected dev certificates in `%LOCALAPPDATA%\ConfigVault\dev-certs\` (outside the repo and database).
3. Creates the `System Administrators` group and initial `admin` user, writing the generated password once to `%LOCALAPPDATA%\ConfigVault\dev-admin-credentials.txt`. Change it after first sign-in and delete that file.
4. Swagger UI is available at `https://localhost:7100/swagger`.

## Run Tests

```powershell
dotnet test ConfigVault.Api.sln
```

## Production Hardening

- Set `Security:KeyWrappingCertThumbprint` and `Security:JwtSigningCertThumbprint` to two separate certificates in the Windows Certificate Store (`LocalMachine\My`). Back up both private keys offline.
- Run `src/ConfigVault.Infrastructure/Scripts/ConfigVault_Hardening.sql` to bind the IIS service account to `ConfigVaultAppRole` (denies `UPDATE`/`DELETE` on `dbo.AuditLogs` and `dbo.SettingValues`).
- Set `CONFIGVAULT_BOOTSTRAP_ADMIN_PASSWORD` only during initial deployment, then remove it after creating named admins with MFA.
