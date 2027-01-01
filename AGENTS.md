# AGENTS.md

Compact guide for AI agents working in this repo. Follow `CLAUDE.md` (behavioral rules) too.

## What this repo is

A **medicines/pharmacy inventory + photo library** app: .NET backend (ASP.NET Core 11) + Angular (v22) frontend. Two data domains — **Medicines** and a tagged **Image** library. Weather is a demo endpoint. **No CI exists** (`.github/workflows` is empty); you must build and verify every change yourself.

## Stack & versions (verified)

- **.NET SDK 11.0.101**, .NET 11, ASP.NET Core 11, EF Core 11, Entity Framework Core DynamicLINQ.
- **Node v26.12.1, npm 12.2.3** for the client.
- **Databases**: Azure SQL (production source of truth) and SQLite (local dev + image backup).

## Project layout

```
BreakingNewGround.slnx                    Solution (slnx)
BreakingNewGround.AppHost/                 Aspire AppHost — orchestrates/launches services
BreakingNewGround.Server/                  Web API + SPA proxy (the main service)
BreakingNewGround.Server.DAL.AzureSQL/     Prod EF Core context (Images, ImageBytes, Tag,
                                            Medicine*, ApplicationUser) + migrations
BreakingNewGround.Server.DAL.SQLite/       Local EF Core context (Medicines only) + migrations
BreakingNewGround.Server.DAL.BackupApp/    Console app: copies Azure SQL data into SQLite DBs
breakingnewground.client/                   Angular v22 frontend
BreakingNewGround.ServiceDefaults/         Shared OpenTelemetry (AIOps) config
```

## Architecture & data flow (important, not obvious from filenames)

- **Source of truth is Azure SQL.** `BreakingNewGround.Server` uses `BreakingNewGround.Server.DAL.AzureSQL.Data.AppDbContext`.
- **Medicines** live in Azure SQL (`Medicine`, `MedicineBodyType`, `MedicineType`, `ExpirationDateIsClose` view).
- **Images are the exception**: blobs (`ImageBytes.Original`/`Thumbnail`) are mirrored to a local SQLite copy (`DAL.SQLite` + `BackupApp`). `BackupApp` copies **Medicines** from Azure SQL into the SQLite medicines DB, and **Images (with tags + bytes)** into the SQLite images DB.
- **ID types differ by domain**: Medicine IDs are `long` (Azure SQL). Image IDs are **GUIDs** (`[Route("api/image/{id:guid}")]`, `Id` defaults to `NEWSEQUENTIALID()`). Don't mix them up.
- **Auth**: JWT Bearer (HS512 / `HmacSha512`). Access token → `localStorage['jwt']`; refresh token → `HttpOnly` cookie. `POST /api/account/register` throws `NotImplementedException` (logic commented out) — do not "fix" it unless asked. `AccountController.GetToken` uses `GetOrCreateAsync` with a **default empty** `RefreshToken` — don't repair.

## How to build & validate

Run from repo root `D:/Docs/Projects/BreakingNewGround`.

**Build the server** (always before validating a backend change; references the client build):
```
dotnet build BreakingNewGround.Server\BreakingNewGround.Server.csproj --nologo -v m
```
Expected: `Build succeeded. 0 Warning(s). 0 Error(s).` The shell may print a `dotnet :` welcome banner and return exit code 1 — that is the first-run .NET welcome message, **not** a failure. Confirm on the "Build succeeded" line.

**Type-check the client** (always after touching client code):
```
npx --prefix "D:/Docs/Projects/BreakingNewGround/breakingnewground.client" tsc --noEmit -p "D:/Docs/Projects/BreakingNewGround/breakingnewground.client/tsconfig.json"
```
Full Angular production build: `npm run build` in `breakingnewground.client` (output → `dist/breakingnewground.client`), which the SPA proxy serves.

**Run the server** (Development profile serves API + SPA via proxy; HTTPS on `https://localhost:7141`, http on `5283`):
```
dotnet run --project BreakingNewGround.Server
```
The SPA proxy requires HTTPS. Run `dotnet dev-certs https --trust` once if the cert is untrusted. The proxy forwards `/api`, `/openapi`, `/scalar` to the API.

**Add a migration** (backend + `DAL.AzureSQL` only; needs `DefaultConnectionAzureSQL` + `Jwt.*` via User Secrets/env):
```
dotnet ef migrations add <Name> --project BreakingNewGround.Server.DAL.AzureSQL\BreakingNewGround.Server.DAL.AzureSQL.csproj --startup-project BreakingNewGround.Server\BreakingNewGround.Server.csproj
```
The SQLite DAL uses `DefaultConnectionSQLite` (`Medicines.sqlite`) and needs no Azure connection.

## Configuration & environment

- Connection strings and JWT settings live in **User Secrets**, not `appsettings.json` (those are empty placeholders). `UserSecretsId = 0e7760b9-8545-44ae-a355-534433a495a4`.
- Set at least `ConnectionStrings:DefaultConnectionAzureSQL`, `Jwt.Key` (min 32 chars), `Jwt.Issuer`, `Jwt.Audience`.
- `DeployOnBuild=true` on the server project rebuilds the Angular app before building (see the `PublishAngular` MSBuild target).

## Known gotchas (don't "fix" without being asked)

- `POST /api/account/register` → `NotImplementedException` (see `AccountController.Register`).
- `AccountController.GetToken` returns a **default empty** `RefreshToken (Expires = DateTime.MinValue)` from `GetOrCreateAsync`. Unknown refresh tokens therefore always fail validation and return `Unauthorized()` — intended.
- Image IDs are GUIDs; Medicine IDs are `long`.
- `ImmutableResponseCacheAttribute` sets cache headers only on 2xx — 404/401 are never cached.
- Committed binary DBs sit in `BreakingNewGround.Server.DAL.SQLite/` (`Medicines.sqlite`, `Meme database.sqlite`).
- No lint/formatter/typecheck pipeline config beyond `tsc --noEmit`; no pre-commit hooks.
- No `.claude/`, `.cursorrules`, `opencode.json`, or `.github/workflows` in this repo.

## Instruction sources

- `CLAUDE.md` (repo root) — behavioral rules an agent must follow (simplicity first, surgical changes, verify against goals).
- `.github/copilot-instructions.md` — repo knowledge/reference doc; mostly corroborates the above.
