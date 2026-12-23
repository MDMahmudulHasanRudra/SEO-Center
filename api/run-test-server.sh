#!/bin/sh
# The API on the throwaway seo_test database, for trying things without touching real data.
cd "$(dirname "$0")/src/Seo.Api"
ConnectionStrings__Db="Host=localhost;Port=5433;Database=seo_test;Username=seo;Password=${DB_PASSWORD:-seo_local_dev}" \
  DataForSeo__ApiKey=sample OpenRouter__ApiKey=sample Crawler__AllowPrivateHosts="${ALLOW_PRIVATE:-false}" exec dotnet run --no-build --no-launch-profile
