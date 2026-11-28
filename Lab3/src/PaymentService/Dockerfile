FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY PaymentService.csproj ./
RUN dotnet restore PaymentService.csproj
COPY . .
RUN dotnet publish PaymentService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5102
ENV DEFAULT_PORT=5102
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-$DEFAULT_PORT} exec dotnet PaymentService.dll"
