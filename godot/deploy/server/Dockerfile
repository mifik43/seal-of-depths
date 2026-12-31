# syntax=docker/dockerfile:1
# Official stable engine; downloaded ZIP is checked against the exact
# SHA-256 from the official Godot release asset metadata before extraction.
FROM debian:13.7-slim@sha256:a72b4433de1cf7d6bae0c4cee74d0547f58601a643b3375f070c51600d63b6b2 AS engine
ARG TARGETARCH
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates curl unzip \
    && rm -rf /var/lib/apt/lists/*
RUN set -eu; \
    case "${TARGETARCH:-amd64}" in \
      amd64) arch=x86_64; sha=df6cc1aa1dab73ae61bfe9607a4cbcd8e9d8312f1c2792bc7234c2c3bb3b8893 ;; \
      arm64) arch=arm64; sha=0d9b5588338eec74d190e0b48f2c5667a67dbfc6571be2ef1372a1363fdda8eb ;; \
      *) echo "Unsupported Godot architecture" >&2; exit 1 ;; \
    esac; \
    file="Godot_v4.8-stable_linux.${arch}"; \
    curl --fail --location --retry 3 --proto '=https' --tlsv1.2 \
      "https://github.com/godotengine/godot-builds/releases/download/4.8-stable/${file}.zip" -o /tmp/godot.zip; \
    echo "${sha}  /tmp/godot.zip" | sha256sum -c -; \
    unzip -q /tmp/godot.zip -d /tmp/godot; \
    install -m 0755 "/tmp/godot/${file}" /usr/local/bin/godot; \
    godot --version | grep -F '4.8.stable.official'
FROM debian:13.7-slim@sha256:a72b4433de1cf7d6bae0c4cee74d0547f58601a643b3375f070c51600d63b6b2
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates fontconfig libfreetype6 util-linux \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd --system --gid 10001 seal \
    && useradd --system --uid 10001 --gid 10001 --home-dir /home/seal --shell /usr/sbin/nologin seal \
    && install -d -m 0750 -o seal -g seal /app /home/seal \
    && install -d -m 0700 -o seal -g seal /data /feedback
COPY --from=engine /usr/local/bin/godot /usr/local/bin/godot
COPY --chown=10001:10001 project.godot /app/project.godot
COPY --chown=10001:10001 scripts/ /app/scripts/
COPY --chown=10001:10001 network/ /app/network/
COPY --chown=10001:10001 scenes/ /app/scenes/
COPY --chown=10001:10001 assets/ /app/assets/
COPY --chmod=0755 deploy/server/entrypoint.sh /usr/local/bin/seal-server
COPY --chmod=0755 deploy/server/healthcheck.sh /usr/local/bin/seal-health
USER 10001:10001
ENV HOME=/home/seal
WORKDIR /app
# Import/class cache must exist before the read-only runtime starts.
RUN godot --headless --path /app --editor --import --quit > /tmp/godot-import.log 2>&1 \
    && if grep -E 'SCRIPT ERROR|Parse Error|^ERROR:' /tmp/godot-import.log; then cat /tmp/godot-import.log; exit 1; fi \
    && rm -f /tmp/godot-import.log
ENTRYPOINT ["/usr/local/bin/seal-server"]
CMD ["serve"]
