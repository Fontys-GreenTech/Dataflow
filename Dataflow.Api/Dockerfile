FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Directory.Build.props (TargetFramework e.d.) en alle projecten waar de Api naar verwijst
# moeten er zijn vóór de restore. Voeg hier een regel toe als er een ProjectReference bijkomt.
COPY ["Directory.Build.props", "./"]
COPY ["Dataflow.Api/Dataflow.Api.csproj", "Dataflow.Api/"]
COPY ["Dataflow.Core/Dataflow.Core.csproj", "Dataflow.Core/"]
COPY ["Dataflow.ResultStore/Dataflow.ResultStore.csproj", "Dataflow.ResultStore/"]
COPY ["Dataflow.Monitoring.Generators/Dataflow.Monitoring.Generators.csproj", "Dataflow.Monitoring.Generators/"]
RUN dotnet restore "Dataflow.Api/Dataflow.Api.csproj"
COPY . .
WORKDIR "/src/Dataflow.Api"
RUN dotnet build "./Dataflow.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Dataflow.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Dataflow.Api.dll"]
