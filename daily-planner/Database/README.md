# PostgreSQL setup

1. Create a PostgreSQL database named `daily_planner` (or update the configured name).
2. Run `schema.sql` against that database.
3. Optionally run `sample-data.sql` to add the example sprint and tasks.
4. Set the `ConnectionStrings:PostgreSql` value in `appsettings.Development.json` to your local PostgreSQL credentials before running the app. The checked-in `change_me` password is only a placeholder.

For a per-user environment variable in PowerShell, use:

```powershell
$env:ConnectionStrings__PostgreSql = "Host=localhost;Port=5432;Database=daily_planner;Username=postgres;Password=YOUR_PASSWORD"
```

The application uses Npgsql as its ADO.NET provider. `TaskRepository` and `SprintRepository` use Npgsql commands and read data directly; Entity Framework is not used.
