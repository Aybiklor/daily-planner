# Ежедневник

ASP.NET Core 9 and PostgreSQL task planner based on the Figma layout.

```powershell
docker compose up -d
dotnet run --project daily-planner/daily-planner.csproj
```

Open the address printed by `dotnet run` and register an account. Each account
has its own tasks and sprints. The old shared records are removed automatically
on the first auth migration. See [database setup](daily-planner/Database/README.md)
for connection settings and volume behavior.
