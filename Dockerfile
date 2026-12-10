FROM mcr.microsoft.com/dotnet/sdk:10.0.400 AS build
WORKDIR /source
COPY . .
RUN dotnet publish src/BankFeeds.Seed --configuration Release --output /app/seed -p:NuGetAudit=false
RUN dotnet publish src/BankFeeds.Import --configuration Release --output /app/import -p:NuGetAudit=false
RUN dotnet publish src/BankFeeds.Mcp --configuration Release --output /app/mcp -p:NuGetAudit=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /statements && chown app:app /statements
USER app
