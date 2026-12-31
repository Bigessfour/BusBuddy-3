FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BusBuddy.sln ./
COPY Directory.Build.props ./
COPY global.json ./
COPY BusBuddy.Core/ BusBuddy.Core/
COPY BusBuddy.Web/ BusBuddy.Web/
RUN dotnet restore BusBuddy.Web/BusBuddy.Web.csproj
RUN dotnet publish BusBuddy.Web/BusBuddy.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BusBuddy.Web.dll"]