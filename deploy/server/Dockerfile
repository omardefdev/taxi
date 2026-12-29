# The image of the server (PLAN-13 section 3.3):  python tools/deploy.py build
# It is built from the root of the repository, and Dockerfile.dockerignore keeps everything else out.
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble@sha256:20ea3ff66cb468380b277c332b64cf816a385e44179a11f43fbd9385de4b0f60 AS build
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /repo
COPY .editorconfig global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet restore src/Taxi.Host --locked-mode -p:PublishReadyToRun=true
ARG TAXI_VERSION
# Compiled ahead of time, because an environment gives the server less than one core: with three tenths of the usual share
# it was ready after 21 s and not after 34 s (D-483). Each release waits for that start twice.
RUN test -n "$TAXI_VERSION" \
    && dotnet publish src/Taxi.Host --configuration Release --no-restore --output /app \
        --runtime linux-x64 --self-contained false -p:PublishReadyToRun=true \
        -p:UseAppHost=false -p:TaxiVersion="$TAXI_VERSION" \
    && rm /app/appsettings.Development.json

# Without a shell and without a package manager, and with the culture data that Arabic needs.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra@sha256:d423e62cc92855b5bfcd0ddde7d03d11731d5e689ec82f7e93a1756302a400a8
WORKDIR /app
COPY --from=build /app .
# The user "app" of the image below. By its number, so that a check can see that it is not root.
USER 1654
EXPOSE 8080
HEALTHCHECK NONE
ENTRYPOINT ["dotnet", "Taxi.Host.dll"]
ARG TAXI_VERSION
ARG TAXI_COMMIT
ARG TAXI_TIME
LABEL org.opencontainers.image.title="taxi-server" \
      org.opencontainers.image.version="$TAXI_VERSION" \
      org.opencontainers.image.revision="$TAXI_COMMIT" \
      org.opencontainers.image.created="$TAXI_TIME"
