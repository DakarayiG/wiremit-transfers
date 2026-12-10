# Multi-stage build for the Wiremit transfers API.

# Stage 1: build with the full .NET SDK (compilers, NuGet). This image is large but is thrown away.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first and restore packages. Docker caches this layer,
# so packages are downloaded again only when a .csproj changes, not on every code change.
COPY src/Wiremit.Transfers.Api/Wiremit.Transfers.Api.csproj   src/Wiremit.Transfers.Api/
COPY src/Wiremit.Transfers.Core/Wiremit.Transfers.Core.csproj src/Wiremit.Transfers.Core/
COPY src/Wiremit.Transfers.Data/Wiremit.Transfers.Data.csproj src/Wiremit.Transfers.Data/
RUN dotnet restore src/Wiremit.Transfers.Api/Wiremit.Transfers.Api.csproj

# Now copy the source and publish a Release build into /app.
COPY src/ src/
RUN dotnet publish src/Wiremit.Transfers.Api/Wiremit.Transfers.Api.csproj -c Release -o /app --no-restore

# Stage 2: run with the much smaller ASP.NET runtime image. Only the published output is copied in.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Run as the image's built-in non-root user, not as root.
USER $APP_UID

# ASP.NET Core in these images listens on port 8080 by default.
EXPOSE 8080
ENTRYPOINT ["dotnet", "Wiremit.Transfers.Api.dll"]