# the build runs on the machine that builds (no emulation): the published IL is the same for amd64 and arm64
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/Api/SipatOnline.Api/SipatOnline.Api.csproj src/Api/SipatOnline.Api/
COPY src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/SipatOnline.BuildingBlocks.Application.csproj src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/
COPY src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/SipatOnline.BuildingBlocks.Domain.csproj src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/
COPY src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/SipatOnline.BuildingBlocks.Endpoints.csproj src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/
COPY src/Modules/Engagement/Application/SipatOnline.Engagement.Application/SipatOnline.Engagement.Application.csproj src/Modules/Engagement/Application/SipatOnline.Engagement.Application/
COPY src/Modules/Engagement/Contracts/SipatOnline.Engagement.Contracts/SipatOnline.Engagement.Contracts.csproj src/Modules/Engagement/Contracts/SipatOnline.Engagement.Contracts/
COPY src/Modules/Engagement/Domain/SipatOnline.Engagement.Domain/SipatOnline.Engagement.Domain.csproj src/Modules/Engagement/Domain/SipatOnline.Engagement.Domain/
COPY src/Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/SipatOnline.Engagement.Endpoints.csproj src/Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/
COPY src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/SipatOnline.Engagement.Infrastructure.csproj src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/
COPY src/Modules/Identity/Application/SipatOnline.Identity.Application/SipatOnline.Identity.Application.csproj src/Modules/Identity/Application/SipatOnline.Identity.Application/
COPY src/Modules/Identity/Contracts/SipatOnline.Identity.Contracts/SipatOnline.Identity.Contracts.csproj src/Modules/Identity/Contracts/SipatOnline.Identity.Contracts/
COPY src/Modules/Identity/Domain/SipatOnline.Identity.Domain/SipatOnline.Identity.Domain.csproj src/Modules/Identity/Domain/SipatOnline.Identity.Domain/
COPY src/Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/SipatOnline.Identity.Endpoints.csproj src/Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/
COPY src/Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/SipatOnline.Identity.Infrastructure.csproj src/Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/
COPY src/Infrastructure/SipatOnline.DevelopmentData/SipatOnline.DevelopmentData.csproj src/Infrastructure/SipatOnline.DevelopmentData/
COPY src/Infrastructure/SipatOnline.Infrastructure/SipatOnline.Infrastructure.csproj src/Infrastructure/SipatOnline.Infrastructure/
COPY src/Modules/Learning/Application/SipatOnline.Learning.Application/SipatOnline.Learning.Application.csproj src/Modules/Learning/Application/SipatOnline.Learning.Application/
COPY src/Modules/Learning/Contracts/SipatOnline.Learning.Contracts/SipatOnline.Learning.Contracts.csproj src/Modules/Learning/Contracts/SipatOnline.Learning.Contracts/
COPY src/Modules/Learning/Domain/SipatOnline.Learning.Domain/SipatOnline.Learning.Domain.csproj src/Modules/Learning/Domain/SipatOnline.Learning.Domain/
COPY src/Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatOnline.Learning.Endpoints.csproj src/Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/
COPY src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SipatOnline.Learning.Infrastructure.csproj src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/
COPY src/Modules/Sipats/Application/SipatOnline.Sipats.Application/SipatOnline.Sipats.Application.csproj src/Modules/Sipats/Application/SipatOnline.Sipats.Application/
COPY src/Modules/Sipats/Contracts/SipatOnline.Sipats.Contracts/SipatOnline.Sipats.Contracts.csproj src/Modules/Sipats/Contracts/SipatOnline.Sipats.Contracts/
COPY src/Modules/Sipats/Domain/SipatOnline.Sipats.Domain/SipatOnline.Sipats.Domain.csproj src/Modules/Sipats/Domain/SipatOnline.Sipats.Domain/
COPY src/Modules/Sipats/Endpoints/SipatOnline.Sipats.Endpoints/SipatOnline.Sipats.Endpoints.csproj src/Modules/Sipats/Endpoints/SipatOnline.Sipats.Endpoints/
COPY src/Modules/Sipats/Infrastructure/SipatOnline.Sipats.Infrastructure/SipatOnline.Sipats.Infrastructure.csproj src/Modules/Sipats/Infrastructure/SipatOnline.Sipats.Infrastructure/
COPY src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/SipatOnline.Tenancy.Application.csproj src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/
COPY src/Modules/Tenancy/Contracts/SipatOnline.Tenancy.Contracts/SipatOnline.Tenancy.Contracts.csproj src/Modules/Tenancy/Contracts/SipatOnline.Tenancy.Contracts/
COPY src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/SipatOnline.Tenancy.Domain.csproj src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/
COPY src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/SipatOnline.Tenancy.Endpoints.csproj src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/
COPY src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/SipatOnline.Tenancy.Infrastructure.csproj src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/
RUN dotnet restore src/Api/SipatOnline.Api/SipatOnline.Api.csproj
COPY src/ src/
RUN dotnet publish src/Api/SipatOnline.Api/SipatOnline.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# curl for the health check, libgssapi for the database driver, ffmpeg for the conversions.
# The Ubuntu archive is asked first. When it does not answer from where the image is built (29/11/2026: for over an
# hour, from GitHub's runners and from outside them), the same packages come from a mirror: they are signed, and apt
# checks the signature whichever address hands them over. A deploy must never wait on one address being up.
RUN set -eu; \
    sources="$(ls /etc/apt/sources.list /etc/apt/sources.list.d/*.sources /etc/apt/sources.list.d/*.list 2>/dev/null || true)"; \
    for file in $sources; do cp -p "$file" "$file.pristine"; done; \
    installed=no; \
    for address in ubuntu azure kernel; do \
        case "$address" in \
            azure) sed -i -E 's#https?://(archive|security)\.ubuntu\.com/ubuntu/?#http://azure.archive.ubuntu.com/ubuntu/#g; s#https?://ports\.ubuntu\.com/ubuntu-ports/?#http://azure.ports.ubuntu.com/ubuntu-ports/#g' $sources ;; \
            kernel) sed -i -E 's#https?://azure\.archive\.ubuntu\.com/ubuntu/?#http://mirrors.edge.kernel.org/ubuntu/#g' $sources ;; \
        esac; \
        if apt-get update -o Acquire::http::Timeout=20 -o Acquire::Retries=1 \
            && apt-get install -y --no-install-recommends curl libgssapi-krb5-2 ffmpeg; then \
            installed=yes; \
            break; \
        fi; \
        echo "The packages did not come from the $address address: trying the next one." >&2; \
    done; \
    for file in $sources; do mv -f "$file.pristine" "$file"; done; \
    rm -rf /var/lib/apt/lists/*; \
    [ "$installed" = "yes" ]

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SipatOnline.Api.dll"]
