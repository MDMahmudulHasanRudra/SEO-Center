# The web app, built into the folders the server serves it from.
FROM node:26-alpine AS web
RUN npm install -g pnpm@10
WORKDIR /src/web
COPY web/package.json web/pnpm-lock.yaml web/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY web ./
RUN pnpm build

FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS server
WORKDIR /src/api
COPY api/src/Seo.Api/Seo.Api.csproj src/Seo.Api/
RUN dotnet restore src/Seo.Api
COPY api/src src
COPY --from=web /src/api/src/Seo.Api/wwwroot src/Seo.Api/wwwroot
COPY --from=web /src/api/src/Seo.Api/Assets/widget.html src/Seo.Api/Assets/widget.html
RUN dotnet publish src/Seo.Api -c Release --no-restore -o /app

# DuckDB reads the open business data the autopilot finds customers in. Its S3 extension is fetched now, not at run time.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine AS duckdb
ARG TARGETARCH
RUN apk add --no-cache libstdc++ \
 && case "$TARGETARCH" in arm64) sum=70b9c629688ba8a76e15021b4b9e2ee5687e04d835d2d2f14367ea698bcca913 ;; *) sum=a4b71ca703c143b1ee198a1d2d4c49778fc6660157098782acb94973a3ebcea1 ;; esac \
 && wget -q -O /tmp/duckdb.tar.gz "https://github.com/duckdb/duckdb/releases/download/v2.0.1/duckdb-cli-linux-${TARGETARCH:-amd64}-musl.tar.gz" \
 && echo "$sum  /tmp/duckdb.tar.gz" | sha256sum -c - \
 && tar -xzf /tmp/duckdb.tar.gz -C /usr/local/bin \
 && duckdb -c "SET extension_directory='/opt/duckdb'; INSTALL httpfs; LOAD httpfs;" \
 && chmod -R a+rX /opt/duckdb

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine
# Chromium renders pages for audits and pictures of shared reports.
RUN apk add --no-cache chromium icu-libs icu-data-full krb5-libs libstdc++ tzdata ttf-dejavu font-noto font-noto-bengali font-noto-emoji
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false KeysFolder=/keys Urls=http://+:8080 Crawler__BrowserPath=/usr/bin/chromium Crawler__NoSandbox=true Places__DuckDb=/usr/local/bin/duckdb Places__Extensions=/opt/duckdb
WORKDIR /app
COPY --from=server /app ./
COPY --from=duckdb /usr/local/bin/duckdb /usr/local/bin/duckdb
COPY --from=duckdb /opt/duckdb /opt/duckdb
RUN mkdir /keys && chown app /keys
USER app
EXPOSE 8080
# Docker marks the app unhealthy when its health address stops answering. wget comes with the Alpine base image.
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/api/health"]
ENTRYPOINT ["dotnet", "Seo.Api.dll"]
