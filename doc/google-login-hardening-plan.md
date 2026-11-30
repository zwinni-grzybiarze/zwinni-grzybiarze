# Google login hardening - development plan

Branch: `develop` (work continues here for now).
Source: code review of `feature/8-logowanie`, verified against the current repo state.
Database: SQLite (`Microsoft.EntityFrameworkCore.Sqlite`). Frontend: Flutter (`src/frontend`).

## Decisions

- Token delivery: one-time code exchange (option B). The JWT never appears in a URL.
- `GET api/grzybiarze/{email}` is removed. `GET api/grzybiarze/me` stays.
- Ports in `launchSettings.json` stay as they are (`http`: 5000, `https`: 7198 / 5032).
- The `Local container (build-local)` launch profile is out of scope (see `launch-profile-cleanup.md`).

## Verification notes

- `WeatherForecastController.cs.new` does not exist. The stray tracked files are
  `OS.Repository/OsDbContext.cs.new` and `OS.Repository/DependencyInjection/ServiceCollectionExtensions.cs.new`.
- `GrzybiarzEntityConfiguration` has no unique index on `Email`, so the unique-race fallback in
  `GrzybiarzRepository.AddAsync` can never trigger.
- `CreateGrzybiarzRequest` is still used by `GrzybiarzDtoMapper.ToModel(CreateGrzybiarzRequest)`.
  Remove the mapper method first, then the class.
- `ApiFactory` sets `Jwt:Secret` to `"dummy-key"` (9 bytes). It must change when the 32-byte check is added.
  `Frontend:Url` must be added to `ApiFactory` as well.
- Migration timestamps are in the future for the whole history (2026-10-27 onwards), not only on this feature.
  Investigate before renaming anything.

## Step 1 [DONE] - Security and configuration (backend)

1. Add `AuthOptions` (`Secret`, `Issuer`, `Audience`) and `FrontendOptions` (`Url`), bound from configuration.
2. Validate `Secret` is at least 32 bytes at startup.
3. Use the options in `Program.cs`, `AuthService` and `AuthController`. Remove the hard-coded
   `"OnlyShrooms.Api"` strings and the direct `IConfiguration` use in the controller.
4. `AuthService.CreateJwt`: whitelist `NameIdentifier`, `Email`, `GivenName`, `Surname`.
5. Cookie `SecurePolicy = SameAsRequest` (or `Always` outside Development).
   Restore `UseHttpsRedirection()` outside Development.
6. `GoogleCallback`: call `SignOutAsync(GoogleCookie.Scheme)` after issuing the code.
7. Remove the `GetByEmail` action from `GrzybiarzController`.
8. Make `AuthService` `internal sealed`.

## Step 2 [DONE] - One-time code exchange

Backend:
- Store codes in `IMemoryCache`: random 32-byte URL-safe code -> JWT, 60 second expiry, removed on first use.
- `GoogleCallback` creates the JWT, stores it, and redirects to `{Frontend:Url}/#/auth/callback?code=...`
  built with `QueryHelpers.AddQueryString`. No email in the URL.
- New `POST api/auth/exchange` (anonymous), body `{ code }`, returns `{ token }`, or 401 for an unknown or expired code.

Frontend (do last):
- `lib/app_router.dart` (line ~48): read `code` instead of `token`.
- `lib/data/auth/auth_repository.dart`: change `completeGoogleLogin(String token, {String? email})`.
- `lib/data/auth/google_auth_repository.dart`: call `POST /api/auth/exchange`, store the returned JWT,
  then call `/api/grzybiarze/me`. Update the doc comments that mention `?token=...&email=...`.
- `lib/data/auth/stub_auth_repository.dart`: update to the new signature.

## Step 3 [DONE] - Identity and data

1. Add `GoogleSubject` to `Grzybiarz` and `GrzybiarzEntity`, with a unique index.
2. Add a unique index on `Email`.
3. One new EF migration for the column and both indexes, with a correct timestamp.
   SQLite rebuilds the table for this, so test it against a copy of an existing database file.
   Existing rows have a null subject and are linked on first login by verified email.
4. `GrzybiarzService.AddAsync`:
   - Require the `sub` claim.
   - Require `email_verified == true` (map it with `ClaimActions.MapJsonKey`; it is not mapped by default).
   - Remove the `"Google"` / `"User"` fallbacks.
   - Update the stored name on later logins.
5. `GrzybiarzRepository`:
   - Look up by `sub` first, then by verified email.
   - Narrow the `catch` to a unique-constraint violation:
     `DbUpdateException` with `InnerException is SqliteException { SqliteErrorCode: 19, SqliteExtendedErrorCode: 2067 }`.

## Step 4 [DONE] - Cleanup

- Delete the two tracked `.new` files.
- Remove `GrzybiarzDtoMapper.ToModel(CreateGrzybiarzRequest)`, then `CreateGrzybiarzRequest`.
- `Program.cs`: remove the unused `using OS.WebApi.Controllers` if no longer needed,
  the double blank line and the commented-out redirect line.
- Fix formatting in `GrzybiarzService` and `GrzybiarzRepository` (`Task <Grzybiarz>`, `if(`, blank lines).
- Check the README against `develop` for the local-run workflow after the script removal.
- Confirm `.env` and the Google secrets are not tracked (currently only `.env.example` is).

## Step 5 [DONE] - Tests

- Integration (`OS.WebApi.IntegrationTests`):
  - Rewrite `GrzybiarzApiTests.cs` (calls `api/grzybiarze` at lines 27, 35, 45, 55, 65) to use `GetMe` with a JWT.
  - `GET api/grzybiarze/{email}` is no longer routable (404 or 405).
  - `GET api/grzybiarze/me` returns 401 without a token.
  - Callback returns Unauthorized when `email` is missing, when `sub` is missing, and when the email is unverified.
  - `POST api/auth/exchange`: valid code works once, a second use returns 401, an unknown or expired code returns 401.
- Services (`OS.Services.Tests`):
  - The JWT contains only whitelisted claims (no `AuthenticationMethod`).
  - Names update on re-login.
- Repository (`OS.Repository.Tests`):
  - Duplicate email and duplicate subject are rejected.
  - Lookup by `sub`.
- Options: a secret shorter than 32 bytes fails at startup.

## Open items

- Migration timestamps: resolved. The system clock is in 2026-11, so the dates are valid.
- README now has a Configuration section. Still to do: manual end-to-end Google login, and applying the migration to a copy of the real database (duplicate emails would break the unique index).
