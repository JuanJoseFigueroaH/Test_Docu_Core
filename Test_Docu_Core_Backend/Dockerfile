FROM mcr.microsoft.com/dotnet/aspnet:8.0-bookworm-slim AS base
WORKDIR /app
EXPOSE 8080
RUN apt-get update && apt-get install -y --no-install-recommends curl && \
    rm -rf /var/lib/apt/lists/*
RUN groupadd -r docucore && useradd -r -g docucore -m docucore
RUN mkdir -p /app/uploads/temp /app/uploads/published && \
    chown -R docucore:docucore /app/uploads

FROM mcr.microsoft.com/dotnet/sdk:8.0-bookworm-slim AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY src/DocuCore.Domain/DocuCore.Domain.csproj src/DocuCore.Domain/
COPY src/DocuCore.Application/DocuCore.Application.csproj src/DocuCore.Application/
COPY src/DocuCore.Infrastructure/DocuCore.Infrastructure.csproj src/DocuCore.Infrastructure/
COPY src/DocuCore.Api/DocuCore.Api.csproj src/DocuCore.Api/
RUN dotnet restore src/DocuCore.Api/DocuCore.Api.csproj \
    --disable-parallel \
    /p:RestoreFallbackFolders=""
COPY src/ src/
WORKDIR /src/src/DocuCore.Api
RUN dotnet publish -c Release -o /app/publish --no-restore \
    /p:RestoreFallbackFolders=""

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER docucore
ENTRYPOINT ["dotnet", "DocuCore.Api.dll"]
