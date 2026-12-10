# Build context: repository root (docker build -f src/AmeSensible.Api/Dockerfile .)

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY .config/dotnet-tools.json .config/
RUN dotnet tool restore
COPY src/Directory.Build.props src/Directory.Packages.props src/
COPY src/AmeSensible.Domain/AmeSensible.Domain.csproj src/AmeSensible.Domain/
COPY src/AmeSensible.Application/AmeSensible.Application.csproj src/AmeSensible.Application/
COPY src/AmeSensible.Infrastructure/AmeSensible.Infrastructure.csproj src/AmeSensible.Infrastructure/
COPY src/AmeSensible.Api/AmeSensible.Api.csproj src/AmeSensible.Api/
RUN dotnet restore src/AmeSensible.Api/AmeSensible.Api.csproj
COPY src/ src/
RUN dotnet publish src/AmeSensible.Api/AmeSensible.Api.csproj -c Release -o /app --no-restore

# Self-contained EF Core migrations bundle, run once before the API starts.
FROM build AS migrations-build
RUN dotnet ef migrations bundle -p src/AmeSensible.Infrastructure -s src/AmeSensible.Api \
    --configuration Release --self-contained -r linux-x64 -o /migrations/efbundle

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrations
COPY --from=migrations-build /migrations/efbundle /efbundle
USER app
ENTRYPOINT ["/efbundle"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    UseHttpsRedirection=false \
    DOTNET_gcServer=0
COPY --from=build /app .
USER app
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD ["dotnet", "AmeSensible.Api.dll", "--healthcheck"]
ENTRYPOINT ["dotnet", "AmeSensible.Api.dll"]
