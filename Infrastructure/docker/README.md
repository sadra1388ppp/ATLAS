# Local MariaDB

This Compose service provides the MariaDB database used by the ATLAS backend during local development.

## Start

From the repository root:

1. Copy `.env.example` to `.env` in this folder.
2. Replace both example passwords with private local values.
3. Start MariaDB:

```powershell
docker compose --env-file Infrastructure/docker/.env -f Infrastructure/docker/docker-compose.yml up -d
```

The database listens on `127.0.0.1:3306` and stores its files in the named `atlas_mariadb_data` volume.

## Stop

```powershell
docker compose --env-file Infrastructure/docker/.env -f Infrastructure/docker/docker-compose.yml down
```

To remove the local database volume as well, use `docker compose down --volumes`. This permanently deletes the local database data.

Never commit the local `.env` file or real credentials. Only `.env.example` belongs in Git.
