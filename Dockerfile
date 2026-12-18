FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
COPY neon-orbit /src
RUN dotnet publish /src -c Release -r linux-x64 --self-contained -o /out

FROM ghcr.io/linuxserver/baseimage-selkies:debiantrixie
LABEL org.opencontainers.image.source=https://github.com/mustefa-dev/cg-lean
RUN apt-get update \
 && apt-get install -y --no-install-recommends libgl1 libegl1 libx11-6 libxrandr2 libxinerama1 libxcursor1 libxi6 \
 && rm -rf /var/lib/apt/lists/*
COPY --from=build /out /opt/neon-orbit
COPY root /
RUN chmod 755 /opt/neon-orbit/NeonOrbit /defaults/autostart_wayland /custom-cont-init.d/10-cg-info /cg-entry.sh /cg-run.sh
ENV PIXELFLUX_WAYLAND=true \
    TITLE="Cloud Gaming" \
    NO_DECOR=true \
    SELKIES_FRAMERATE="60" \
    SELKIES_ENCODER="h264enc,jpeg"
EXPOSE 3000 3001
ENTRYPOINT ["/cg-entry.sh"]
