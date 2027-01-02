FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
ARG TARGETARCH
WORKDIR /app

# Map Docker's TARGETARCH to .NET's Alpine RID
RUN case "$TARGETARCH" in \
        amd64) echo "linux-musl-x64" > /tmp/rid ;; \
        arm64) echo "linux-musl-arm64" > /tmp/rid ;; \
        *) echo "Unsupported arch: $TARGETARCH" >&2; exit 1 ;; \
    esac

COPY src/*.csproj ./
RUN dotnet restore -r $(cat /tmp/rid)

COPY src/ ./
RUN dotnet publish -r $(cat /tmp/rid) -c Release -o out --self-contained true

# build runtime image with DoD CA Certificates
FROM docker.io/cingulara/openrmf-base:1.15.00
RUN apk update && apk upgrade && rm -rf /var/cache/apk/*

RUN mkdir /app
WORKDIR /app
COPY --from=build-env /app/out .
# Fix for broken build on Docker in GH is to put RUN true between multiple COPY statements :(
RUN true
COPY src/nlog.config /app/nlog.config
RUN true

# Create a group and user
RUN addgroup --system --gid 1001 openrmfgroup \
&& adduser --system -u 1001 --ingroup openrmfgroup --shell /bin/sh openrmfuser
RUN chown openrmfuser:openrmfgroup /app

USER 1001
# start the application
ENTRYPOINT ["./openrmf-api-controls"]

LABEL org.opencontainers.image.source=https://github.com/Cingulara/openrmf-api-controls
LABEL org.opencontainers.image.authors="dale.bingham@cingulara.com"
LABEL org.opencontainers.image.description="This is the controls internal API to talk to the backend for controls and CCI type data for OpenRMF OSS"
LABEL org.opencontainers.image.vendor="Cingulara LLC and Tutela LLC"
LABEL org.opencontainers.image.title="OpenRMF OSS Controls internal API"