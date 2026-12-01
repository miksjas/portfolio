FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/DeviceTelemetry.Api/DeviceTelemetry.Api.csproj src/DeviceTelemetry.Api/
RUN dotnet restore src/DeviceTelemetry.Api/DeviceTelemetry.Api.csproj
COPY src/ src/
RUN dotnet publish src/DeviceTelemetry.Api -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DeviceTelemetry.Api.dll"]
