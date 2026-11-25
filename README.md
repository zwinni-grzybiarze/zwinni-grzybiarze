# OnlyShrooms
## Local docker deployment

Full rebuild + start (removes any old `onlyshrooms` container first):

```bash
./run-lan.sh
```

This will build the Docker image and start the containers. The application will be available at `http://localhost:8080`.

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

