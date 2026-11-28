FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ExternalApi.csproj ./
RUN dotnet restore ExternalApi.csproj
COPY . .
RUN dotnet publish ExternalApi.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5105
ENV DEFAULT_PORT=5105
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet ExternalApi.dll"
