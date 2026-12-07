# ---------- 1 etapas: programos kompiliavimas ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Autoservisas.Api/Autoservisas.Api.csproj -c Release -o /app

# ---------- 2 etapas: paleidimas ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Autoservisas.Api.dll"]