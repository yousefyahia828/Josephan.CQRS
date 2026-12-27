# Build context: the repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY Directory.Build.props Directory.Packages.props ./
COPY benchmark/Directory.Build.props benchmark/
COPY ["benchmark/K6 API LoadTest/", "benchmark/K6 API LoadTest/"]
RUN dotnet publish "benchmark/K6 API LoadTest" -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "K6 API LoadTest.dll"]