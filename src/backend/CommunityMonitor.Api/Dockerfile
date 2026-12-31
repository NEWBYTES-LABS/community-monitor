FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY CommunityMonitor.Api/CommunityMonitor.Api.csproj CommunityMonitor.Api/packages.lock.json CommunityMonitor.Api/
RUN dotnet restore CommunityMonitor.Api/CommunityMonitor.Api.csproj --locked-mode

COPY . .
RUN dotnet publish CommunityMonitor.Api/CommunityMonitor.Api.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
ARG APK_UPGRADE_EPOCH=0
RUN : "${APK_UPGRADE_EPOCH}" && apk upgrade --no-cache
WORKDIR /app
COPY --from=build --chown=app:app /app/publish .
USER app

ENV API_PORT=8090
ENV ASPNETCORE_URLS=http://+:8090
EXPOSE 8090
HEALTHCHECK --interval=30s --timeout=3s --start-period=30s --retries=3 CMD wget -qO- "http://127.0.0.1:${API_PORT}/healthz" >/dev/null || exit 1
ENTRYPOINT ["dotnet", "CommunityMonitor.Api.dll"]
