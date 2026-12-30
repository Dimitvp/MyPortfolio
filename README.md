# MyPortfolio
My portfolio created with ASP .NET Core

## Deploy
A push to `master` builds, tests and publishes the site to https://dimitar-nikolov.net (`.github/workflows/deploy.yml`).
The server keeps its own `.env` and `docker-compose.yml`. A deploy stops before touching the live site if a setting is missing in `.env`,
or if `docker-compose.yml` here differs from the server's copy; after changing it, copy it to `/opt/portfolio` by hand before merging.
The deploy key can run only `deploy/portfolio-deploy.sh`, which is installed on the server as `/usr/local/bin/portfolio-deploy`.
