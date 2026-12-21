# Build context is the repository root (see DockerfileContext in OS.WebApi.csproj).
# docker build -f src/backend/OnlyShrooms/OS.WebApi/Dockerfile -t onlyshrooms .

# Runtime base image (also used by Visual Studio fast mode)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER root
RUN mkdir -p /data /data/logs && chown -R $APP_UID:$APP_UID /data
USER $APP_UID
WORKDIR /app
EXPOSE 8080
ENV ConnectionStrings__Default="Data Source=/data/onlyshrooms.db"
ENV Logging__Directory=/data/logs

# Flutter web build. This stage is only used to produce static files.
# Pin an exact version so rebuilds reuse the ~1.5GB layer (never :stable/:latest).
# Cirrus Labs stopped publishing after 3.44.0 (May 2026); adrianjagielak continues
# the same image tags — keep in sync with local `flutter --version`.
FROM ghcr.io/adrianjagielak/flutter:3.47.9 AS frontend
WORKDIR /src/frontend
COPY src/frontend/pubspec.yaml src/frontend/pubspec.lock ./
RUN flutter pub get
COPY src/frontend/ ./
# Empty API_BASE => same-origin requests (required for LAN phone / PWA installs).
# --pwa-strategy=none: avoid a caching service worker (stale UI after redeploy).
RUN flutter build web --release --no-wasm-dry-run \
    --pwa-strategy=none \
    --dart-define=USE_MOCK_DATA=false \
    --dart-define=API_BASE=

# .NET build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src/backend/OnlyShrooms
COPY src/backend/OnlyShrooms/ ./
RUN dotnet restore "OS.WebApi/OS.WebApi.csproj"
RUN dotnet build "OS.WebApi/OS.WebApi.csproj" -c $BUILD_CONFIGURATION --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "OS.WebApi/OS.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-build /p:UseAppHost=false

# Final image: API + Flutter web in wwwroot
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=frontend /src/frontend/build/web ./wwwroot
VOLUME ["/data"]
ENTRYPOINT ["dotnet", "OS.WebApi.dll"]