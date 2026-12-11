FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CafeHub.sln .
COPY src/CafeHub.Domain/CafeHub.Domain.csproj src/CafeHub.Domain/
COPY src/CafeHub.Application/CafeHub.Application.csproj src/CafeHub.Application/
COPY src/CafeHub.Infrastructure/CafeHub.Infrastructure.csproj src/CafeHub.Infrastructure/
COPY src/CafeHub.Api/CafeHub.Api.csproj src/CafeHub.Api/
RUN dotnet restore src/CafeHub.Api/CafeHub.Api.csproj
COPY src/ src/
RUN dotnet publish src/CafeHub.Api/CafeHub.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CafeHub.Api.dll"]
