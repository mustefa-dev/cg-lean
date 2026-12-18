FROM debian:trixie-slim
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl ca-certificates zstd \
 && rm -rf /var/lib/apt/lists/*
COPY starter/cg-start.sh /cg-start.sh
RUN chmod 755 /cg-start.sh
ENV PATH="/lsiopy/bin:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin" \
    HOME="/config" \
    LANGUAGE="en_US.UTF-8" \
    LANG="en_US.UTF-8" \
    TERM="xterm" \
    S6_CMD_WAIT_FOR_SERVICES_MAXTIME="0" \
    S6_VERBOSITY="1" \
    S6_STAGE2_HOOK="/docker-mods" \
    VIRTUAL_ENV="/lsiopy" \
    DISPLAY=":1" \
    SELKIES_INTERPOSER="/usr/lib/selkies_input_interposer.so" \
    SELKIES_WEBCAM_INTERPOSER="/usr/lib/selkies_v4l2_interposer.so" \
    FAKE_UDEV_LIB="/opt/lib/libudev.so.1.0.0-fake" \
    NVIDIA_DRIVER_CAPABILITIES="all" \
    DISABLE_DRI3="false" \
    SELKIES_ENCODER="h264enc,jpeg" \
    SELKIES_ENABLE_BASIC_AUTH="false" \
    SELKIES_VIDEO_STREAMING_MODE="false" \
    SELKIES_ALLOWED_ORIGINS="*" \
    SELKIES_APP_LOGS="false" \
    SELKIES_QUARANTINE_XDG="off" \
    SELKIES_RATE_CONTROL_MODE="crf,cbr" \
    QT_QPA_PLATFORMTHEME="gtk3" \
    SHELL="/bin/bash" \
    __GL_SYNC_TO_VBLANK="0" \
    TITLE="Cloud Gaming" \
    PIXELFLUX_WAYLAND="true" \
    NO_DECOR="true" \
    SELKIES_FRAMERATE="60" \
    START_DOCKER="false"
EXPOSE 3000 3001
ENTRYPOINT ["/cg-start.sh"]
