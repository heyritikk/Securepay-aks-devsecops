# ==============================================================================
# STAGE 1: BUILD (Uses full .NET 10 SDK — never shipped to production)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Set working directory inside the build container
WORKDIR /src

# Copy ONLY the .csproj first to leverage Docker layer caching for NuGet restore
COPY src/SecurePay.Api/SecurePay.Api.csproj src/SecurePay.Api/

# Restore NuGet dependencies (cached unless .csproj changes)
RUN dotnet restore src/SecurePay.Api/SecurePay.Api.csproj

# Now copy the remaining API source code
COPY src/SecurePay.Api/ src/SecurePay.Api/

# Publish a trimmed, Release-mode build without debug symbols or unnecessary files
RUN dotnet publish src/SecurePay.Api/SecurePay.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ==============================================================================
# STAGE 2: RUNTIME (Hardened Chiseled image — NO shell, NO package manager, NON-ROOT)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final

# Explicitly bind Kestrel to unprivileged port 8080 (non-root users cannot bind port 80/443)
ENV ASPNETCORE_HTTP_PORTS=8080

# Document the listening port for Docker / Kubernetes
EXPOSE 8080

# Set runtime working directory
WORKDIR /app

# Copy ONLY the compiled publish output from Stage 1 (SDK & source code stay behind)
COPY --from=build /app/publish .

# Chiseled images include built-in non-root user 'app' (UID 1654) — enforce it explicitly
USER app

# Run the .NET 10 API using exec form (ensures PID 1 receives SIGTERM for graceful AKS shutdown)
ENTRYPOINT ["dotnet", "SecurePay.Api.dll"]