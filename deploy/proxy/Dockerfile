# The reverse proxy of an environment (PLAN-13 section 3.5):  python tools/deploy.py build
# Caddy with its standard modules and the module for the limits. go.sum holds the hash of every part, and
# limits.sh changes one line of the module after that.
FROM golang:1.26-alpine@sha256:4d2cf55d41880773be5cf6ad35fbdd53d3555d44e476a7892594482eac973bbe AS build
WORKDIR /proxy
ENV CGO_ENABLED=0 GOTOOLCHAIN=local GOFLAGS=-mod=readonly GOTELEMETRY=off
COPY go.mod go.sum main.go limits.sh ./
RUN go mod vendor && sh limits.sh && go build -mod=vendor -trimpath -ldflags="-w -s" -o /out/caddy .
COPY licenses.sh ./
RUN sh licenses.sh /out/licenses
RUN mkdir /out/data

FROM alpine:3.24@sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
COPY --from=build /out/caddy /usr/bin/taxi-proxy
COPY --from=build /out/licenses /usr/share/licenses
COPY Caddyfile answers.caddy /etc/taxi-proxy/
# The certificates that the proxy gets by itself, and the state of its authority. The one place that it writes.
COPY --from=build --chown=1654:1654 /out/data /data
ENV XDG_DATA_HOME=/data XDG_CONFIG_HOME=/data/config
USER 1654
EXPOSE 80 443
HEALTHCHECK NONE
ENTRYPOINT ["taxi-proxy"]
CMD ["run", "--config", "/etc/taxi-proxy/Caddyfile"]
ARG TAXI_VERSION
ARG TAXI_COMMIT
ARG TAXI_TIME
LABEL org.opencontainers.image.title="taxi-proxy" \
      org.opencontainers.image.version="$TAXI_VERSION" \
      org.opencontainers.image.revision="$TAXI_COMMIT" \
      org.opencontainers.image.created="$TAXI_TIME"
