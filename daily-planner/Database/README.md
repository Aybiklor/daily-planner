# PostgreSQL

Run `docker compose up -d` from the repository root, then start the application:

```powershell
dotnet run --project daily-planner/daily-planner.csproj
```

Compose exposes PostgreSQL on `localhost:5433` by default, avoiding a local
Windows PostgreSQL service on port 5432. The development connection string
matches this port. Override `POSTGRES_PORT`, `POSTGRES_PASSWORD`, and
`ConnectionStrings__PostgreSql` together when changing the connection.

At startup the application applies `migration-auth.sql`, `migration-status.sql`,
and `schema.sql` in a
database transaction. The first upgrade from the old shared schema deletes the
old tasks and sprints because they had no owner. Subsequent startups preserve
users and their data. The status migration changes existing `in_progress` tasks
to `open`; tasks already marked `done` remain completed. New Docker volumes start with empty tables; register an
account in the browser to begin.

PostgreSQL data persists in the `postgres_data` Docker volume. `docker compose
down` does not delete it.
