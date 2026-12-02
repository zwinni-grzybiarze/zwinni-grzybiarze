# OnlyShrooms

Flutter **web/PWA** frontend for "shroom picking" management (lab project reframed from “projects / students / tasks”).

Brand name: **OnlyShrooms**. Package: `onlyshrooms`.

## Stack

| Piece | Choice |
|-------|--------|
| Routing | `go_router` |
| State / DI | `flutter_riverpod` |
| HTTP | `dio` (HTTP repos only) |
| Session | JWT in `flutter_secure_storage` |
| Layout | responsive breakpoints in `lib/core/responsive.dart` |

## Run (Chrome)

Mock:

```bash
flutter pub get
flutter run -d chrome --dart-define=USE_MOCK_DATA=true
```

Real API (backend on `http://localhost:8080`, see the [root README](../../README.md) for the three ways to run the app and the Google login setup):

```bash
flutter run -d web-server --web-port 5173 \
  --dart-define=USE_MOCK_DATA=false \
  --dart-define=API_BASE=http://localhost:8080
```

Google login redirects back to the backend's `Frontend:Url`, so start the backend with the `Backend only (Flutter dev)` profile (`Frontend__Url=http://localhost:5173`).

VS Code: launch configs live in the repo [`.vscode/launch.json`](../../.vscode/launch.json) (`cwd`: `src/frontend`).

### Useful dart-defines

| Define | Default | Meaning |
|--------|---------|---------|
| `USE_MOCK_DATA` | `false` | Mock repos vs Dio → REST |
| `API_BASE` | `http://localhost:8080` | Backend origin |
| `BASIC_AUTH_USER` / `BASIC_AUTH_PASSWORD` | `admin` / `admin` | Placeholder Basic Auth|

Defined in `lib/core/config.dart`.

## Tests

```bash
flutter test
flutter test integration_test
flutter analyze
```

Coverage: domain models, `PageResponse`, mock repository CRUD, stub auth, list controller, responsive breakpoints.
The acceptance tests run the app router and real HTTP repositories against an
in-memory API; they do not require a backend, emulator, or external identity
provider.

To run the acceptance tests in a web browser, start ChromeDriver and run:

```bash
chromedriver --port=4444
```

In another terminal:

```bash
flutter drive \
  --driver=test_driver/integration_test.dart \
  --target=integration_test/app_workflow_test.dart \
  -d web-server
```

The web run requires Chrome and ChromeDriver; `flutter build web` only verifies
the production app build and does not execute the acceptance tests.

## Build PWA

```bash
flutter build web --dart-define=USE_MOCK_DATA=false --dart-define=API_BASE=
```

- Output: `build/web`
- `manifest.json` is set up for installable PWA (`display: standalone`)
- Empty `API_BASE` → same-origin API calls (needed when the phone opens the LAN URL)

### Try on a phone (same Wi‑Fi)

From the repo root:

```bash
./run-lan.sh
```

1. Find this machine’s LAN IP (`ip a` / `ipconfig`).
2. On the phone open `http://<lan-ip>:8080`.

Desktop: `docker compose up --build` → `http://localhost:8080`.

## Project layout

```text
lib/
  main.dart / app.dart / app_router.dart / app_theme.dart
  core/           # config, dio client, Spring-like Page DTO, responsive
  domain/         # Grzybobranie (flexible fields), Zadanie, Grzybiarz, status
  data/
    auth/         # AuthRepository + GoogleAuthRepository (backend-driven Google OAuth); StubAuthRepository is test-only
    grzybobranie/ # interface + Mock* + Http*
  features/
    auth/         # login
    grzybobrania/ # list / detail / edit + Riverpod controllers
```

## Routes

Full table (shell tabs, auth, overlays, query params): [`doc/app-shape.md`](doc/app-shape.md#routing).
| `/login` | Google login |
| `/auth/callback` | Completes the Google login (exchanges the one-time `code` for a JWT) |

Unauthenticated users are redirected to `/login` (`go_router` + auth `refreshListenable`).

## Domain notes (FE ↔ BE)

- Lab mapping: Projekt → **Grzybobranie**, Student → **Grzybiarz**, Zadanie → **Zadanie**.
- `Grzybobranie` is intentionally **flexible** (`id` + `nazwa` + `fields` map) until the C# contract is frozen. UI uses provisional keys from issue #43: `opis`, `lokalizacja`, `status`, `dataOd`, `dataDo`.
`PLANOWANE` \| `ODROCZONE` \| `W_TOKU` \| `ZAKONCZONE` \| `ZARCHIWIZOWANE`.
- List responses expect a Spring-style page envelope (`content`, `totalElements`, `totalPages`, `number`, `size`).

### Provisional API

```text
GET/POST          /api/grzybobrania
GET/PUT/DELETE    /api/grzybobrania/{id}
GET               /api/grzybobrania?nazwa=&page=&size=&sort=
GET/POST          /api/grzybobrania/{id}/zadania
PUT/DELETE        /api/zadania/{id}
GET/POST/DELETE   /api/grzybobrania/{id}/czlonkowie[/{grzybiarzId}]
```

## Auth

Login uses **`GoogleAuthRepository`** (`lib/data/auth/google_auth_repository.dart`), a backend-driven Google OAuth flow with no Google SDK in the app:

1. `/login` sends the current tab to `GET {API_BASE}/api/auth/google/login`.
2. The backend runs the Google consent flow and redirects to `{Frontend:Url}/#/auth/callback?code=<code>`.
3. `/auth/callback` exchanges the one-time code (valid 60 seconds, single use) via `POST /api/auth/exchange` for a JWT.
4. The JWT is stored in `flutter_secure_storage` (key `jwt`) and sent as a Bearer header by the Dio client. The session is restored from it via `GET /api/grzybiarze/me`.

`StubAuthRepository` is no longer wired into the app; it is kept only for its unit test.

## App shape (design, routing, conventions)

Shared guide for humans and any IDE/agent:

→ **[`doc/app-shape.md`](doc/app-shape.md)**

Theme, shell chrome, full route table, navigation rules, responsive layout, and list/detail/edit patterns. Keep that doc in sync when you add screens or routes.

## Responsive UI

Breakpoints in `lib/core/responsive.dart` (details in `doc/app-shape.md`):

- **compact** `< 600` - phones / narrow pane  
- **medium** `600–1023`  
- **expanded** `≥ 1024`  

List/detail/edit/login adapt padding, search layout, FAB, and tab labels automatically.

## Related GitHub issues

- #43 / #44 — grzybobrania UI  
- #42 — zadania  
- #40 — członkowie  
- #45 — backend counterpart  
- #8 / #39 — real auth (later)