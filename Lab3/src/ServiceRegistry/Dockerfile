FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ServiceRegistry.csproj ./
RUN dotnet restore ServiceRegistry.csproj
COPY . .
RUN dotnet publish ServiceRegistry.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5101
ENV DEFAULT_PORT=5101
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet ServiceRegistry.dll"
