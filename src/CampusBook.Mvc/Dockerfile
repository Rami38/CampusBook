# Build from the repo root:  docker build -f src/CampusBook.Mvc/Dockerfile -t campusbook-mvc .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/CampusBook.Core/CampusBook.Core.csproj src/CampusBook.Core/
COPY src/CampusBook.Mvc/CampusBook.Mvc.csproj src/CampusBook.Mvc/
RUN dotnet restore src/CampusBook.Mvc/CampusBook.Mvc.csproj
COPY src/ src/
RUN dotnet publish src/CampusBook.Mvc/CampusBook.Mvc.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "CampusBook.Mvc.dll"]
