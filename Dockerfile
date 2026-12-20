#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# Chiseled: no shell, package manager or login tools to patch. Extra: ICU for the label cultures, which fail to load without it.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
# The release workflow passes the tag; 0.0.0 marks a build that is not a release.
ARG VERSION=0.0.0
WORKDIR /src
COPY ["ELabel.csproj", "."]
# One architecture only: the packages carry native libraries for every platform, most of the image otherwise.
RUN dotnet restore "./ELabel.csproj" -a $TARGETARCH -p:Configuration=$BUILD_CONFIGURATION
COPY . .
WORKDIR "/src/."
RUN dotnet build "ELabel.csproj" -c $BUILD_CONFIGURATION -a $TARGETARCH -p:Version=$VERSION --no-restore -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
ARG VERSION=0.0.0
RUN dotnet publish "ELabel.csproj" -c $BUILD_CONFIGURATION -a $TARGETARCH -p:Version=$VERSION --no-self-contained --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ELabel.dll"]