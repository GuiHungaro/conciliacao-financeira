# Contexto de build: a raiz do repositório.
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /repo
COPY src/Conciliacao.Domain/*.csproj src/Conciliacao.Domain/
COPY src/Conciliacao.Application/*.csproj src/Conciliacao.Application/
COPY src/Conciliacao.Infrastructure/*.csproj src/Conciliacao.Infrastructure/
COPY src/Conciliacao.Api/*.csproj src/Conciliacao.Api/
RUN dotnet restore src/Conciliacao.Api
COPY src src
RUN dotnet publish src/Conciliacao.Api --no-restore --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Conciliacao.Api.dll"]
