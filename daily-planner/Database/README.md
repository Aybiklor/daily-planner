# PostgreSQL

`docker compose up -d --build` запускает PostgreSQL вместе с приложением.
База доступна только внутри сети Docker. Пароль задаётся в `.env` через
`POSTGRES_PASSWORD`; `ConnectionStrings__PostgreSql` передаётся приложению
автоматически. Для локального запуска через `dotnet run` потребуется отдельно
доступный PostgreSQL и собственная строка подключения.

At startup the application applies `migration-auth.sql`, `migration-status.sql`,
and `schema.sql` in a
database transaction. The first upgrade from the old shared schema deletes the
old tasks and sprints because they had no owner. Subsequent startups preserve
users and their data. The status migration changes existing `in_progress` tasks
to `open`; tasks already marked `done` remain completed. New Docker volumes start with empty tables; register an
account in the browser to begin.

PostgreSQL data persists in the `postgres_data` Docker volume. `docker compose
down` does not delete it.
