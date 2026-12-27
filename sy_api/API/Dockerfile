FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/data \
    && chmod 0775 /app/data
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["sy_api/sy_api.slnx", "./sy_api/"]
COPY ["sy_api/API/API.csproj", "./sy_api/API/"]
COPY ["sy_api/Infrastructure/Infrastructure.csproj", "./sy_api/Infrastructure/"]
COPY ["sy_api/Service/Service.csproj", "./sy_api/Service/"]
COPY ["sy_api/Tests/Tests.csproj", "./sy_api/Tests/"]
RUN dotnet restore "./sy_api/API/API.csproj" --source https://api.nuget.org/v3/index.json
COPY sy_api ./sy_api
WORKDIR /src/sy_api/API
RUN dotnet publish "./API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "API.dll"]