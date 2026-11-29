# OnlyShrooms
## Running the application

There are three ways to run the application. All of them use `http://localhost:8080` for the backend, which is the
only address registered with Google for login (`http://localhost:8080/signin-google`). Because they share that port,
**run only one at a time** and make sure port 8080 is free (`docker compose stop` before a local scenario, and stop the
local backend before starting the container).

| # | Scenario | Use it for |
|---|----------|------------|
| 1 | Container | deployment, trying the app as deployed |
| 2 | Visual Studio, backend + built frontend | backend debugging |
| 3 | Visual Studio backend + `flutter run` | frontend debugging (hot reload) |

## 1. Container (deployment)

```bash
docker compose up --build
```

Open `http://localhost:8080`.

```bash
docker rm -f onlyshrooms onlyshrooms-dev 2>/dev/null || true
docker compose up --build --force-recreate --remove-orphans
```

App: `http://localhost:8080`.
### Configuration

Before the first run, copy `.env.example` to `.env` (it is git-ignored, never commit it) and fill in:

- `Jwt__Secret` - signing key for the API tokens, **at least 32 bytes**; the app refuses to start with a shorter one.
- `Authentication__Google__ClientId` / `Authentication__Google__ClientSecret` - Google OAuth credentials.

The frontend URL used for the post-login redirect defaults to `http://localhost:8080` (`Frontend__Url` overrides it).

## Local debugging (scenarios 2 and 3)

### Prerequisites

- Visual Studio with the .NET 10 SDK.
- The Flutter SDK on `PATH`. The container build pins Flutter 3.47.9 (see `Dockerfile`); a different local version can produce a slightly different frontend.

### Secrets

Locally the container's `.env` is not used. Set the same values as user secrets, from `src/backend/OnlyShrooms/OS.WebApi`:

```powershell
dotnet user-secrets set "Jwt:Secret" "<random string, at least 32 bytes>"
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>"
```

If one is missing, the backend stops at startup and lists what is missing.

### 2. Backend debugging: `Backend + built frontend`

Select the `Backend + built frontend` launch profile and press F5. The backend serves a Flutter web build from
`OS.WebApi/wwwroot` (git-ignored). A Debug build runs `flutter build web` automatically when any file under `src/frontend`
is newer than that build, so the first F5 takes a while. Open `http://localhost:8080`.

- Skip the Flutter build with `-p:SkipFrontendBuild=true`.
- The build also runs for scenario 3, because MSBuild cannot tell which profile is selected. It is harmless.

### 3. Frontend debugging: `Backend only (Flutter dev)`

1. Select the `Backend only (Flutter dev)` launch profile and press F5. It sets `Frontend__Url=http://localhost:5173`, so the post-login redirect returns to the Flutter dev server.
2. Start the frontend:

```powershell
cd src/frontend
flutter run -d web-server --web-port 5173 --dart-define=API_BASE=http://localhost:8080
```

3. Open `http://localhost:5173`. To use `-d chrome` with another Chromium browser (for example Brave), set `CHROME_EXECUTABLE` to its executable first.

### Google login

Nothing to register beyond `http://localhost:8080/signin-google`. The login always starts at and returns to the backend on
port 8080, and only the final redirect to the frontend differs between scenarios.

