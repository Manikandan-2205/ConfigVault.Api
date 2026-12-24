# ConfigVault System Architecture & Design

ConfigVault is a centralized, encrypted on-premises configuration server built on **.NET 10**, **ASP.NET Core**, **ASP.NET Core MVC (Admin Portal)**, and **SQL Server**.

## High-Level Architecture

```mermaid
flowchart LR
    Apps["Server Apps / Websites (.NET 10)"] -->|"HTTPS + RS256 JWT + Client SDK"| API["ConfigVault.Api (ASP.NET Core)"]
    Desktop["Windows Desktop Apps"] -->|"HTTPS + Negotiate -> Client-Visible JWT"| API
    Browser["Admin Browser"] -->|"HTTPS + HttpOnly Cookie (BFF)"| Admin["ConfigVault.Admin (ASP.NET Core MVC + Tailwind)"]
    Admin -->|"Server-to-Server HTTPS + RS256 JWT"| API
    API -->|"RSA-OAEP-SHA256 / RS256"| Certs["Windows Certificate Store (2 Separate Certs)"]
    API -->|"EF Core (Windows Auth)"| Sql["SQL Server: ConfigVault"]
    Apps -.->|"Offline fallback (72h)"| Dpapi["Local DPAPI Cache"]
```

## Two-Repository Layout

Both repositories build and test independently with zero cross-repo relative path coupling:

### 1. `ConfigVault.Api` (Clean Architecture — 4 Layers)
- **`ConfigVault.Domain`** *(Layer 1 — Domain)* — Pure entities (`Application`, `EnvironmentEntity`, `ApplicationKey`, `Setting`, `SettingValue`, `ApiClient`, `User`, `Group`, `UserGroup`, `GroupAccess`, `AuditLog`), enums (`AppRole`, `ActorTypes`, `SettingValueTypes`, `AuditActions`), and domain security primitives (`ValueCrypto` AES-256-GCM, `IpAllowListMatcher`). Zero external package or project dependencies.
- **`ConfigVault.Application`** *(Layer 2 — Application)* — Feature-oriented use cases (`ApiClients`, `Applications`, `Audit`, `Auth`, `Configuration`, `Groups`, `Settings`, `Users`), DTOs/request models, `FluentValidation` validators, `AppError` (`FluentResults`), persistence & security abstractions (`Abstractions/Persistence`, `Abstractions/Security`), options, and `VaultClaimTypes`. Depends only on `ConfigVault.Domain`.
- **`ConfigVault.Infrastructure`** *(Layer 3 — Infrastructure)* — `ConfigVaultDbContext`, per-entity EF Core Fluent API configurations, migrations, `DbInitializer`, repositories, `UnitOfWork`, `KeyCertificateProvider`, `EnvelopeEncryptionService`, `JwtTokenService`, `PasswordHasherService` (PBKDF2-SHA512), `SecretHasher` (salted HMAC-SHA256), `TotpService` (RFC 6238), and SQL hardening scripts (`ConfigVault_Hardening.sql`). Depends on `ConfigVault.Application`.
- **`ConfigVault.Api`** *(Layer 4 — Presentation / HTTP)* — Thin controllers injecting Application interfaces and returning `result.ToActionResult(this, ...)`, `ApiResponse<T>` envelopes, correlation ID middleware, security headers middleware, global exception handler, RS256 JWT Bearer + Windows Negotiate auth, rate limiting, and Swagger UI.
- **`ConfigVault.Tests`** — Layer-organized unit and service-flow tests (`Domain/`, `Application/`, `Infrastructure/`, `Api/`).

### 2. `ConfigVault.Client` (MVC Admin UI + App SDK)
- **`ConfigVault.Admin`** — **ASP.NET Core MVC (.NET 10)** web application using strongly-typed ViewModels/InputModels, `.cshtml` Views, a centralized **Tailwind CSS v4** theme + responsive accessible UI, strict CSP with zero inline JS, and the **Backend-for-Frontend (BFF)** pattern (`IServerTokenVault` keeps real RS256 JWTs strictly in server memory; browsers hold only an opaque `HttpOnly`, `SameSite=Strict` cookie; one-time secret/reveal display uses `IOneTimeSecretStore` with PRG redirects).
- **`ConfigVault.ClientSdk`** — Reusable .NET 10 library for consuming apps with JWT caching, retry with exponential backoff + jitter, Windows DPAPI local cache (72h TTL), automatic cache wipe on `401`/`403`, and `builder.Configuration.AddConfigVault(...)`.
- **`ConfigVault.Client.Tests`** — Tests DPAPI encryption/expiry/deletion and `403` fail-closed cache wiping.

## Standard Request / Response Flow

```mermaid
sequenceDiagram
    participant C as Client / Admin UI
    participant Ctrl as Thin Controller (Api)
    participant Svc as Use-Case Service (Application)
    participant Repo as EF Core Repository (Infrastructure)
    participant Db as SQL Server (ConfigVault)

    C->>Ctrl: HTTP Request + Bearer JWT
    Ctrl->>Svc: Call Interface Method
    Svc->>Svc: Validate (FluentValidation) & Check RBAC
    Svc->>Repo: Load/Save Domain Entity
    Repo->>Db: Parameterized SQL Query
    Db-->>Repo: Encrypted Rows
    Repo-->>Svc: Domain Entities
    Svc-->>Ctrl: FluentResults Result<T>
    Ctrl-->>C: ApiResponse<T> JSON + X-Correlation-Id
```

Every endpoint — including validation errors, `401`, `403`, `404`, `409`, `423`, `429`, and `500` — returns the same JSON envelope:

```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": { "key": "Smtp:Password", "value": "example", "valueType": "secret", "version": 2 },
  "errors": [],
  "traceId": "00-...",
  "timestamp": "2026-12-24T17:30:00Z"
}
```

## Database Schema (Database: `ConfigVault`)

Connection string configured in `src/ConfigVault.Api/appsettings.json`:

```text
Server=localhost;Database=ConfigVault;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;
```

Tables: `Applications`, `Environments` (seeded: `Dev`, `Test`, `Prod`), `ApplicationKeys`, `Settings`, `SettingValues`, `ApiClients`, `Users`, `Groups`, `UserGroups`, `GroupAccess`, `AuditLogs`.

## Security Controls

1. **Envelope Encryption** — Each application has a unique random 256-bit DEK wrapped by the X.509 Key Wrapping certificate (RSA-OAEP-SHA256). Each value is encrypted with AES-256-GCM, random 12-byte nonce, 16-byte tag, and AAD context `$"{applicationId}|{environmentId}|{keyName}|{version}"`.
2. **Separate Certificates** — Key wrapping and JWT signing MUST use different X.509 certificates (enforced at startup).
3. **Production Cert Safety** — Auto-generated DPAPI-protected dev certificates are allowed ONLY in `Development`. Outside Development, missing thumbprints fail startup immediately.
4. **Token Isolation** — Runtime config endpoints read `app_id` and `env_id` strictly from JWT claims (never URL/query). Revoked clients and IP allowlist changes take effect immediately on the next request.
5. **Desktop Safety** — Windows Negotiate SSO issues tokens marked `client_visible_only=true`, returning only settings flagged `IsClientVisible`.
6. **MFA & Lockout** — Passwords hashed with PBKDF2-SHA512 (210k iterations). MFA TOTP secrets are encrypted with the master cert. Challenge tokens (`purpose=mfa_verify`) are rejected on all regular API endpoints. Repeated failures trigger automatic account lockout.
7. **Immutable History & Append-Only Audit** — `SettingService.RollbackAsync` writes a new version with a fresh nonce. `ConfigVault_Hardening.sql` denies `UPDATE`/`DELETE` on `dbo.AuditLogs` and `dbo.SettingValues`.
8. **Zero Secret Leakage** — Settings list endpoints never return plaintext; `POST .../reveal` requires `Editor+` and is audited. Audit logs and global error responses never contain values, secrets, passwords, or tokens.
9. **Minimal Optimized API Surface** — Only required, actively used endpoints are exposed (`admin/mfa/disable` was removed so only a System Admin can reset MFA). Runtime reads use a single SQL inner join returning only `CurrentVersion` rows (never historical ciphertext blobs). Dashboard and Groups use SQL `COUNT`/projection queries with `AsNoTracking()`.

## Optimized API Endpoints

| Area | Method & Route | Purpose |
| --- | --- | --- |
| Health | `GET /api/v1/health` | Health check (`ApiResponse` with `traceId`) |
| Auth | `POST /api/v1/auth/token` | App login (secret or mTLS cert) → RS256 JWT |
| Auth | `POST /api/v1/auth/windows` | Desktop Windows SSO → client-visible JWT |
| Auth | `POST /api/v1/auth/admin/login` | Admin UI login (or MFA challenge) |
| Auth | `POST /api/v1/auth/admin/mfa/verify` | Verify 6-digit TOTP code → Admin JWT |
| Auth | `GET /api/v1/auth/profile` | Current user profile & groups |
| Auth | `POST /api/v1/auth/admin/mfa/setup` | Generate encrypted TOTP secret |
| Auth | `POST /api/v1/auth/admin/mfa/confirm` | Confirm TOTP & enable MFA |
| Auth | `POST /api/v1/auth/admin/change-password` | Change own local password |
| Config | `GET /api/v1/config?prefix=` | Read current app/env keys (JWT-scoped) |
| Config | `GET /api/v1/config/{*key}` | Read one current key (JWT-scoped) |
| Apps | `GET, POST /api/v1/admin/applications` | List / create application (+ DEK v1) |
| Apps | `PUT /api/v1/admin/applications/{id}` | Update / toggle active |
| Apps | `POST /api/v1/admin/applications/{id}/rotate-key` | Rotate per-app 256-bit DEK |
| Envs | `GET /api/v1/admin/environments` | Environment lookup (`Dev`, `Test`, `Prod`) |
| Settings | `GET, POST /api/v1/admin/settings` | List masked metadata / create v1 |
| Settings | `PUT /api/v1/admin/settings/{id}` | Update metadata or append new version |
| Settings | `POST /api/v1/admin/settings/{id}/reveal` | Audited plaintext reveal (`Editor+`) |
| Settings | `GET /api/v1/admin/settings/{id}/history` | Version metadata history |
| Settings | `POST /api/v1/admin/settings/{id}/rollback` | Roll back by creating a new version |
| Clients | `GET, POST /api/v1/admin/clients` | List / create client (secret shown once) |
| Clients | `PUT /api/v1/admin/clients/{id}` | Edit IPs/expiry or revoke immediately |
| Clients | `POST /api/v1/admin/clients/{id}/rotate-secret` | Rotate client secret (shown once) |
| Users | `GET, POST /api/v1/admin/users` | List / create user |
| Users | `PUT /api/v1/admin/users/{id}` | Update user & group memberships |
| Users | `POST /api/v1/admin/users/{id}/unlock` | Clear lockout |
| Users | `POST /api/v1/admin/users/{id}/reset-password` | Admin password reset (+ unlock) |
| Users | `POST /api/v1/admin/users/{id}/reset-mfa` | Admin MFA reset |
| Groups | `GET, POST /api/v1/admin/groups` | List projected summaries / create group |
| Groups | `GET, PUT /api/v1/admin/groups/{id}` | Group detail / edit group |
| Groups | `POST /api/v1/admin/groups/{id}/members` | Add member |
| Groups | `DELETE /api/v1/admin/groups/{id}/members/{userId}` | Remove member |
| Groups | `PUT /api/v1/admin/groups/{id}/access` | Grant or update `(App, Env, Role)` |
| Groups | `DELETE /api/v1/admin/groups/{id}/access/{appId}/{envId}` | Remove access rule |
| Audit | `GET /api/v1/admin/dashboard` | Single-call summary + recent audits |
| Audit | `GET /api/v1/admin/audit` | Paged audit log query |
