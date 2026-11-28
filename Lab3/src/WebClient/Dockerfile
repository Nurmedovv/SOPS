FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY WebClient.csproj ./
RUN dotnet restore WebClient.csproj
COPY . .
RUN dotnet publish WebClient.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5104
ENV DEFAULT_PORT=5104
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet WebClient.dll"
