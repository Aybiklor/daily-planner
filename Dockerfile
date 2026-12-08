FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY daily-planner/daily-planner.csproj daily-planner/
RUN dotnet restore daily-planner/daily-planner.csproj
COPY daily-planner/ daily-planner/
RUN dotnet publish daily-planner/daily-planner.csproj -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /app/keys && chown -R app:app /app/keys
USER app
ENTRYPOINT ["dotnet", "daily-planner.dll"]
