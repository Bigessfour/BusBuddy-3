FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && curl -fsSL https://deb.nodesource.com/setup_22.x | bash - \
    && apt-get install -y --no-install-recommends nodejs \
    && rm -rf /var/lib/apt/lists/*
COPY BusBuddy.sln ./
COPY Directory.Build.props ./
COPY global.json ./
COPY BusBuddy.Core/ BusBuddy.Core/
COPY BusBuddy.Web/ BusBuddy.Web/
WORKDIR /src/BusBuddy.Web
RUN npm ci && npm run build:css
WORKDIR /src
RUN dotnet restore BusBuddy.Web/BusBuddy.Web.csproj
RUN dotnet publish BusBuddy.Web/BusBuddy.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

RUN dotnet tool install --global dotnet-ef --version 10.0.1
ENV PATH="/root/.dotnet/tools:${PATH}"
# Publish restores Core without linux-x64; efbundle needs net10.0/linux-x64 assets.
RUN dotnet restore BusBuddy.Core/BusBuddy.Core.csproj -r linux-x64
RUN dotnet ef migrations bundle \
    --project BusBuddy.Core/BusBuddy.Core.csproj \
    --startup-project BusBuddy.Core/BusBuddy.Core.csproj \
    --framework net10.0 \
    --self-contained \
    --runtime linux-x64 \
    --configuration Release \
    -o /app/publish/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .
ENTRYPOINT ["dotnet", "BusBuddy.Web.dll"]