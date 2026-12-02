# Build from the repo root:  docker build -f src/CampusBook.Api/Dockerfile -t campusbook-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/CampusBook.Core/CampusBook.Core.csproj src/CampusBook.Core/
COPY src/CampusBook.Data/CampusBook.Data.csproj src/CampusBook.Data/
COPY src/CampusBook.Api/CampusBook.Api.csproj src/CampusBook.Api/
RUN dotnet restore src/CampusBook.Api/CampusBook.Api.csproj
COPY src/ src/
RUN dotnet publish src/CampusBook.Api/CampusBook.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "CampusBook.Api.dll"]
