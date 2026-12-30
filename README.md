# MyPortfolio
My portfolio created with ASP .NET Core

## Deploy
A push to `master` builds, tests and publishes the site to https://dimitar-nikolov.net (`.github/workflows/deploy.yml`).
The server keeps its own `.env`; a deploy stops before touching the live site if a setting from `docker-compose.yml` is missing there.
