# Launch profile cleanup

Branch: `feature/68-google-login-security-improvement`. Paths below are relative to the repo root unless stated otherwise;
`OS.WebApi` is `src/backend/OnlyShrooms/OS.WebApi`. Work is done in Visual Studio 2026 on Windows (PowerShell).

## Goal

Keep exactly three ways of running the application and the launch profiles that support them. Remove everything else.

All three scenarios use the **same Google OAuth redirect URI**, the one already registered for the container:
`http://localhost:8080/signin-google`. The backend therefore always listens on `http://localhost:8080`, and the three scenarios are never run at the same time (they share that port).

| # | Scenario | Backend | Frontend | How to start |
|---|----------|---------|----------|--------------|
| 1 | Deployment | container | built into the image, served by the backend | `docker compose up --build` from the repo root |
| 2 | Backend debugging | Visual Studio (F5) | Flutter web build served by the backend from `wwwroot` | profile `Backend + built frontend` |
| 3 | Frontend debugging | Visual Studio (F5) | `flutter run` (hot reload) on `http://localhost:5173` | profile `Backend only (Flutter dev)` plus the `flutter run` command below |

## How Google login works in all three scenarios

1. The frontend sends the browser to `http://localhost:8080/api/auth/google/login`.
2. Google calls back to `http://localhost:8080/signin-google` (registered, never changes).
3. The backend redirects the browser to `Frontend:Url`, as `{Frontend:Url}/#/auth/callback?code=...` (`AuthController.GoogleCallback`).

Only step 3 differs between scenarios:

| Scenario | `Frontend:Url` | Where it comes from |
|----------|----------------|---------------------|
| 1 and 2 | `http://localhost:8080` | `appsettings.json` default |
| 3 | `http://localhost:5173` | `Frontend__Url` environment variable set by the launch profile (not a secret, so not in user secrets) |

Verified in code: `Program.cs` binds the `Frontend` section into `FrontendOptions`, environment variables (including those from
`launchSettings.json`) override `appsettings.json`, and the callback redirect uses `frontendOptions.Url`. The login start URL is built from
the request host, so it stays on 8080. CORS already allows any loopback origin, so the Flutter dev server on 5173 can call the API.
No code change is needed for scenario 3.

## Target launch profiles (`OS.WebApi/Properties/launchSettings.json`)

Only these two profiles remain:

- `Backend + built frontend` (scenario 2): runs the project on `http://localhost:8080`, environment `Development`.
  The Flutter web app is built into `OS.WebApi/wwwroot` by the `BuildFrontendLocal` MSBuild target in `OS.WebApi.csproj`. `wwwroot/` is git-ignored.
- `Backend only (Flutter dev)` (scenario 3): same as above, plus `Frontend__Url=http://localhost:5173`.
  The frontend is started separately:

  ```powershell
  cd src/frontend
  flutter run -d web-server --web-port 5173 --dart-define=API_BASE=http://localhost:8080
  ```

  Open `http://localhost:5173` in the browser. With `-d chrome`, set `CHROME_EXECUTABLE` to use a different Chromium browser (for example Brave).

Scenario 1 has no Visual Studio profile. It is started with `docker compose up --build`.

## Secrets and configuration

| Setting | Container (scenario 1) | Local (scenarios 2 and 3) |
|---------|------------------------|---------------------------|
| `Jwt:Secret` (at least 32 bytes) | `.env` as `Jwt__Secret` | user secrets |
| `Authentication:Google:ClientId` | `.env` as `Authentication__Google__ClientId` | user secrets |
| `Authentication:Google:ClientSecret` | `.env` as `Authentication__Google__ClientSecret` | user secrets |

Local setup, from `OS.WebApi`:

```powershell
dotnet user-secrets set "Jwt:Secret" "<random string, at least 32 bytes>"
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>"
```

At startup, `StartupConfigurationCheck` (already implemented) lists every missing value of the three keys above, together with these instructions,
so a developer who cannot start the app sees the reason immediately.
`ConnectionStrings:Default` and `Frontend:Url` have defaults in `appsettings.json` and are not checked.

## Already done on this branch (uncommitted)

- `OS.WebApi/OS.WebApi.csproj`: first version of the `BuildFrontendLocal` target (Debug only, incremental on a few Flutter folders).
- `.gitignore`: `src/backend/OnlyShrooms/OS.WebApi/wwwroot/` is ignored.
- `OS.WebApi/Properties/launchSettings.json`: temporary `http-8080` profile (replaced in Step 1).
- `OS.WebApi/Infrastructure/StartupConfigurationCheck.cs` and its call in `Program.cs`.

## Implementation steps

Each step is self-contained: build and verify, then commit, before starting the next one.

### Step 1: Launch profiles

- Replace all profiles in `launchSettings.json` with `Backend + built frontend` and `Backend only (Flutter dev)` (see above). This removes
  `http` (port 5000), `https` (7198 / 5032), the temporary `http-8080`, `Local container (build-local)` (runs the untracked `run-local.ps1`) and
  `Container (Dockerfile)` (the Dockerfile moved to the repo root in commit `9025884`, so it fails, and it ignores `.env` and the data volume).
- Both profiles use `commandName: Project`, `applicationUrl: http://localhost:8080`, `ASPNETCORE_ENVIRONMENT=Development`.
  The second adds `Frontend__Url=http://localhost:5173`.
- Verify: the solution builds, and both profiles appear in the Visual Studio start dropdown.

### Step 2: Reliable frontend build for `Backend + built frontend`

A developer may never have built the Flutter app, and the profile must still run the latest frontend. Rework `BuildFrontendLocal` in `OS.WebApi.csproj`:

1. Watch all Flutter sources under `src/frontend` (everything except `build/` and `.dart_tool/`), not only `lib`, `web`, `assets` and the pubspec files.
2. Declare those files as `UpToDateCheckInput` items, so the Visual Studio fast up-to-date check does not skip the build after a Dart-only change.
3. Clear `wwwroot` before copying, so files from older builds do not linger.
4. Fail with a clear message when the Flutter SDK is not found (`Flutter SDK not found. Install it, or build with -p:SkipFrontendBuild=true`).
5. Keep it Debug-only, and keep the `-p:SkipFrontendBuild=true` opt-out.

Known limits to document in the README:

- The target cannot know which profile is selected, so scenario 3 also runs the Flutter build when sources changed. It is wasted time, but harmless.
- The Dockerfile pins Flutter 3.47.9. Local SDKs can differ, so the local build can differ slightly from the container.

Verify: delete `OS.WebApi/wwwroot`, press F5 on `Backend + built frontend`, and confirm the UI loads at `http://localhost:8080`.
Then change a Dart file only, press F5 again, and confirm the change is visible.

### Step 3: Visual Studio container tooling cleanup

- In `OS.WebApi.csproj`, remove `DockerfileContext` (`..\..\..\..`) and `DockerDefaultTargetOS`.
- Remove the `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` package reference (decided: it is unused). If package versions are managed centrally
  (`Directory.Packages.props`), remove its `PackageVersion` entry too.
- Delete leftovers of the old local-build approach if they still exist: `build-local.*`, `run-local.*`.
- Delete the tracked stray files `OS.Repository/OsDbContext.cs.new` and `OS.Repository/DependencyInjection/ServiceCollectionExtensions.cs.new`.
- Do **not** delete `Dockerfile.local`, `certs-local/` or `compose.override.yml`: they are the proxy workaround (see the last section).
- Verify: solution builds, and `docker compose up --build` still works.

### Step 4: README and onboarding

- Describe the three scenarios and how to start each.
- Add the user-secrets setup and the `.env` equivalent from the table above.
- State that port 8080 must be free (run `docker compose stop` before starting scenario 2 or 3, and stop the local backend before starting the container).
- Add the Flutter prerequisites for scenarios 2 and 3, and the known limits from Step 2.
- Add the Google OAuth note: nothing to register beyond `http://localhost:8080/signin-google`.

### Step 5: End-to-end verification

For each scenario, with port 8080 free and the secrets set:

1. Scenario 1: `docker compose up --build`, log in with Google at `http://localhost:8080`, and check the main page loads grzybobrania.
2. Scenario 2: F5 on `Backend + built frontend`, log in at `http://localhost:8080`, hit a breakpoint in a controller.
3. Scenario 3: F5 on `Backend only (Flutter dev)`, run the `flutter run` command, log in at `http://localhost:5173`, and confirm hot reload works.

Note: the 500 on the main page that started this work has not been diagnosed yet. If it still appears in scenario 2 or 3, the exception shows in the Visual Studio Output window.
Investigate it separately from this cleanup.

## Reproducible local build behind the corporate proxy (to do, separate workload)

Behind the Hitachi Energy / Zscaler TLS inspection, `docker compose build` fails at `flutter pub get`
(`Got TLS error trying to find package flutter_lints`) because the build containers do not trust the corporate CA.
Teammates outside the firewall are not affected, so the fix must stay local and must not change the tracked
`Dockerfile` or `compose.yml`.

Current manual workaround (git-ignored through `.git/info/exclude`, not tracked):

- `certs-local/*.crt` holds the Hitachi Energy and Zscaler CA certificates exported from the Windows certificate store.
- `Dockerfile.local` is a copy of `Dockerfile` that adds `COPY certs-local/*.crt /usr/local/share/ca-certificates/`,
  `RUN update-ca-certificates` and `ENV SSL_CERT_FILE=/etc/ssl/certs/ca-certificates.crt` to the `frontend` and `build` stages.
- `compose.override.yml` points the `onlyshrooms` service at `Dockerfile.local`.

Why it is not reproducible yet:

- `Dockerfile.local` is a snapshot and has to be edited by hand whenever `Dockerfile` changes.
- The certificate export and file generation were done once by hand and are not scripted.

Goal: a local, repeatable way to rebuild and restart the container (scenario 1) behind the proxy.
Ideas to evaluate:

- A local, untracked script that exports the CA certificates, generates `Dockerfile.local` from `Dockerfile`, and runs
  `docker compose up -d --build`.
- Or an optional tracked build argument or secret in the `Dockerfile` for extra CA certificates, which does nothing when
  none are given and so does not affect the rest of the team.

Flutter on the host uses the Windows certificate store, so scenarios 2 and 3 are usually not affected. If the `BuildFrontendLocal` target fails with TLS errors, this is the cause.

Notes:

- `compose.live.yml` and `deploy-live.sh` do not use `compose.override.yml` and are unaffected.
- The old image caused a stale UI and a missing `/api/auth/google/login` route. Always rebuild the image instead of
  copying files into a running container.
