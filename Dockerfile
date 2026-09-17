FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source

COPY ["global.json", "."]
COPY ["FptuXperience.Admin.sln", "."]
COPY ["src/FptuXperience.Admin.Api/FptuXperience.Admin.Api.csproj", "src/FptuXperience.Admin.Api/"]
COPY ["src/FptuXperience.Admin.Application/FptuXperience.Admin.Application.csproj", "src/FptuXperience.Admin.Application/"]
COPY ["src/FptuXperience.Admin.Domain/FptuXperience.Admin.Domain.csproj", "src/FptuXperience.Admin.Domain/"]
COPY ["src/FptuXperience.Admin.Infrastructure/FptuXperience.Admin.Infrastructure.csproj", "src/FptuXperience.Admin.Infrastructure/"]
COPY ["tests/FptuXperience.Admin.IntegrationTests/FptuXperience.Admin.IntegrationTests.csproj", "tests/FptuXperience.Admin.IntegrationTests/"]
RUN dotnet restore FptuXperience.Admin.sln

COPY . .
RUN dotnet publish src/FptuXperience.Admin.Api/FptuXperience.Admin.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "FptuXperience.Admin.Api.dll"]
