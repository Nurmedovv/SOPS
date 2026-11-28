FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OrdersService.csproj ./
RUN dotnet restore OrdersService.csproj
COPY . .
RUN dotnet publish OrdersService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5106
ENV DEFAULT_PORT=5106
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet OrdersService.dll"
