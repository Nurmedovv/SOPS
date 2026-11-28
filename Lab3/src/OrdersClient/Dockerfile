FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OrdersClient.csproj ./
RUN dotnet restore OrdersClient.csproj
COPY . .
RUN dotnet publish OrdersClient.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5107
ENV DEFAULT_PORT=5107
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet OrdersClient.dll"
