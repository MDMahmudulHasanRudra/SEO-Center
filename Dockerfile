# The web app, built into the folders the server serves it from.
FROM node:24-alpine AS web
RUN npm install -g pnpm@10
WORKDIR /src/web
COPY web/package.json web/pnpm-lock.yaml web/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY web ./
RUN pnpm build

FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS server
WORKDIR /src/api
COPY api/src/Seo.Api/Seo.Api.csproj src/Seo.Api/
RUN dotnet restore src/Seo.Api
COPY api/src src
COPY --from=web /src/api/src/Seo.Api/wwwroot src/Seo.Api/wwwroot
COPY --from=web /src/api/src/Seo.Api/Assets/widget.html src/Seo.Api/Assets/widget.html
RUN dotnet publish src/Seo.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
# Chromium renders pages for audits and pictures of shared reports.
RUN apk add --no-cache chromium icu-libs icu-data-full krb5-libs tzdata ttf-dejavu font-noto font-noto-bengali font-noto-emoji
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false KeysFolder=/keys Urls=http://+:8080 Crawler__BrowserPath=/usr/bin/chromium Crawler__NoSandbox=true
WORKDIR /app
COPY --from=server /app ./
RUN mkdir /keys && chown app /keys
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Seo.Api.dll"]
