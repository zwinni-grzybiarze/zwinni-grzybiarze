# OnlyShrooms frontend — app shape

Shared conventions for humans and agents (any IDE). Keep UI, routing, and feature layout consistent with this doc and the code it references.

**Canonical sources**

| Concern | File |
|---------|------|
| Theme tokens | `lib/app_theme.dart` |
| Shared glass / paper chrome | `lib/ui/forest_chrome.dart` |
| Root chrome / background | `lib/app.dart` |
| Routes / auth redirects | `lib/app_router.dart` |
| Transitions / `popOrGo` | `lib/core/navigation.dart` |
| Breakpoints / `AdaptivePage` | `lib/core/responsive.dart` |
| Shell AppBar + bottom nav | `lib/features/shell/main_shell.dart` |
| Compile-time config | `lib/core/config.dart` |

Package name: `onlyshrooms`. Brand: **OnlyShrooms**. UI copy: **Polish**.

---

## Stack & folders

| Piece | Choice |
|-------|--------|
| Routing | `go_router` (`goRouterProvider`) |
| State | `flutter_riverpod` + feature `ChangeNotifier` controllers |
| HTTP | `dio` via `createApiClient()` |
| Mock vs API | `AppConfig.useMockData` (`USE_MOCK_DATA`) |
| Web URLs | `HashUrlStrategy` in `main.dart` (`/#/...`) |

```text
lib/
  main.dart, app.dart, app_router.dart, app_theme.dart
  core/           # config, api_client, navigation, responsive, PageResponse
  domain/         # Grzybobranie, Zadanie, Grzybiarz, statuses, chat message
  data/<area>/    # abstract *Repository + Mock* / Http* (+ hub clients)
  features/
    shell/        # MainShell only — bottom nav + brand AppBar
    auth/         # login panels, reset, confirmed, callback
    grzybobrania/ # list / detail / edit + controller
    zadania/      # list / detail / edit + controller
    chat/         # ChatPage + controller
    profil/       # ProfilPage, users list, user profile
```

**Conventions**

- New screen → `features/<area>/` with `*_page.dart`; shared logic in `*_controller.dart`.
- Data access only through repository interfaces in `data/`; wire Mock vs Http in the provider using `AppConfig.useMockData`.
- Domain types stay free of Flutter UI imports.
- Prefer extending existing list → detail → edit patterns over inventing new page shapes.

---

## Routing

Defined in `lib/app_router.dart`. Auth gate: unsigned users → `/login`; signed-in on `/login` → `/`.

### Public (no shell)

| Path | Notes |
|------|--------|
| `/login` | `?panel=login\|register\|forgot` → `LoginPage` |
| `/register` | Redirect → `/login?panel=register` |
| `/auth/forgot-password` | Redirect → `/login?panel=forgot` |
| `/auth/callback` | OAuth / email callback (`token`, `email`) |
| `/auth/confirmed` | Email confirm (`token`, `error=1`) |
| `/auth/reset-password` | Reset form (`token`) |

### Shell tabs (`StatefulShellRoute.indexedStack` → `MainShell`)

Keep tab order aligned with bottom nav destinations:

| Index | Path | Label | Page |
|-------|------|-------|------|
| 0 | `/` | Grzybobrania | `GrzybobraniaListPage` |
| 1 | `/zadania` | Zadania | `ZadaniaListPage` |
| 2 | `/chat` | Chat | `ChatPage` |
| 3 | `/profil` | Profil | `ProfilPage` |

Do **not** nest detail/edit under shell branches. Do **not** add a second bottom nav outside `MainShell`.

### Overlay / stack routes (own AppBar, no bottom nav)

| Path | Page | Query / params |
|------|------|----------------|
| `/grzybobrania/new` | create edit | — |
| `/grzybobrania/:id` | detail | `?tab=zadania` → tasks tab |
| `/grzybobrania/:id/edit` | edit | — |
| `/zadania/new` | create | `grzybobranieId`, `returnToGrzybobranieId`, `returnTo` |
| `/zadania/:id` | detail | `returnTo` |
| `/zadania/:id/edit` | edit | `returnTo` |
| `/uzytkownicy` | users list | — |
| `/uzytkownicy/:id` | user profile | — |

### Navigation rules

- Tab switches / home: `context.go(...)`. Brand title in shell → `context.go('/')`.
- Open detail/edit/new: `context.push(...)` so back works.
- Back on overlay pages: `popOrGo(context, fallback)` from `core/navigation.dart` (pop if possible, else `go` fallback).
- Shell list bodies: `noTransitionPage` / builder with no slide.
- Auth flows that should feel soft: `authTransitionPage` (fade + slight vertical drift).
- Deep links that only remap panels stay as redirects (see `/register`, forgot).

When adding a route: update `app_router.dart`, this table, and match transition style to neighbors (auth vs overlay vs shell).

---

## Shell & page chrome

- Root (`app.dart`): full-bleed `assets/images/app_background.png` + lighter scrim + forest vignette. Scaffolds stay **transparent**.
- Shared chrome lives in `lib/ui/forest_chrome.dart` (`ForestGlass`, `ForestAppBar`, `ForestNavBar`, `BrandLockup`, `PaperPanel`, `AuthGlassCard`).
- **MainShell AppBar**: frosted forest glass, cream hairline, tappable `BrandLockup` (mark + `OnlyShrooms`).
- **NavigationBar**: same four destinations inside a full-width glass bar. On `medium`/`expanded`, destinations cluster in a 560px center group. Chat may show unread `Badge` with `inactiveFilterBackground`.
- Overlay pages: same `ForestAppBar`; `BackButton` + `popOrGo`; actions (edit/delete) as `IconButton`s; optional `TabBar` with cream indicator (compact: icon+text; wide: text).

---

## Visual design

### Palette — `OnlyShroomsTheme` only

| Token | Hex | Role |
|-------|-----|------|
| `forest` | `#1B4332` | Glass bars |
| `moss` | `#2D6A4F` | Primary / FAB / indicator / CTAs |
| `leaf` | `#40916C` | Secondary / w toku |
| `cream` | `#F0EAD2` | Text/icons on dark chrome; tab indicator |
| `paper` | `#F6F1E4` | Cards, fields, dialogs |
| `bark` | `#081C15` | Text on light fills |
| `mist` / `amber` | `#74C69D` / `#D4A373` | Status pills |
| `inactiveFilterBackground` | `#F4D8B8` | Unread badge |
| `detailPanelBackground` | paper @ 0.95 | Form/detail panels |
| `glassFill` | forest @ 0.72 | Frosted bars |

Do not invent brand colors in widgets. Extend `OnlyShroomsTheme.light()` for shared component themes.

### Layout

- Page bodies: `AdaptivePage` (or `pagePadding` / `contentMaxWidth` / `formMaxWidth`).
- Breakpoints: compact `<600`, medium `<1024`, expanded `≥1024`.
- Compact: denser padding, icon-only search, filter menu, plain FAB, icon+text tabs.
- Wider: extended FAB, filter menu, text tabs.
- Auth: centered column `maxWidth: 420`, cream brand headline, existing panel motion — not Material slide.

### Components

- **Cards**: `ForestListCard` — paper fill, moss/status leading edge, radius 16; `ListTile` for rows.
- **Inputs**: filled paper, radius 12; auth → `AuthTextField`.
- **Primary**: `FilledButton` moss + cream, radius 12. **Secondary on glass**: paper fill + bark text.
- **Type**: `Outfit` for UI, `Fraunces` for brand/display titles.
- **Auth / profile**: `AuthGlassCard` / `ForestGlass` over the photo; keep the existing field and button order.
- **Chat**: `AdaptivePage` capped with `chatMaxWidth`; composer sits in a glass bar.
- **FAB**: wrap with `ColumnFab` so wide screens keep it on the content column.
- **Sheets**: cream bg, top radius 16, drag handle, bark titles.
- **Filters**: `FilterWellButton` + paper `MenuAnchor` checkboxes; same search / filter / Szukaj row on every width.
- List meta / pagination: cream `bodySmall`. Loading: centered `CircularProgressIndicator` (cream on dark).
- Destructive actions: confirm dialog first.

```dart
// ✅ tokens + AdaptivePage
body: AdaptivePage(child: ForestListCard(child: ListTile(...)))

// ❌ opaque scaffold / one-off colors
Scaffold(backgroundColor: Colors.white, appBar: AppBar(backgroundColor: Colors.deepPurple))
```

---

## Feature UI pattern (list / detail / edit)

Mirror `grzybobrania` / `zadania`:

1. **List** (shell tab): `AdaptivePage` → `SearchToolbar` → `ListView` of `ForestListCard`s → `CreamPager`; `ColumnFab` → `…/new`.
2. **Detail** (overlay): `ForestAppBar` + optional tabs; body in `AdaptivePage` / `PaperPanel`; load in `addPostFrameCallback`.
3. **Edit/create** (overlay): form in `PaperPanel`; save `FilledButton`; cancel/back via `popOrGo`.

Controllers expose `loading` / `error` / page or `selected`; pages `watch` and call `notifier` methods — avoid putting API calls in widgets.

---

## Config agents should respect

| Define | Role |
|--------|------|
| `USE_MOCK_DATA` | Mock repos vs HTTP |
| `API_BASE` | API origin; empty on web → `Uri.base.origin` |
| `BASIC_AUTH_*` | Placeholder basic auth |
| `KEYCLOAK_*` / `OIDC_*` | OIDC (see `AppConfig`) |

---

## Checklist for new UI work

1. Route in `app_router.dart` + table above; shell vs overlay chosen correctly.
2. Colors/theme from `OnlyShroomsTheme`; transparent scaffold over global background.
3. Responsive via `AdaptivePage` / `isCompact`.
4. Navigation: `go` for tabs, `push` + `popOrGo` for overlays.
5. Repository behind provider; Polish copy; match existing list/detail/edit chrome.
