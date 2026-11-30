# Finalizes the dnf-installed minimal root (from build-base.sh) into a bootc image.
ARG RAW_IMAGE=localhost/lindoes-base-raw:build

FROM ${RAW_IMAGE}
COPY base/ /
COPY build/ /tmp/lindoes-build/
# finalize-base.sh empties /tmp, so branding runs first.
RUN bash /tmp/lindoes-build/branding.sh && bash /tmp/lindoes-build/finalize-base.sh
LABEL containers.bootc=1
LABEL ostree.bootable=1
LABEL org.opencontainers.image.title="LinDoes base"
LABEL org.opencontainers.image.description="Minimal Fedora bootc base for LinDoes"
STOPSIGNAL SIGRTMIN+3
CMD ["/sbin/init"]
RUN bootc container lint
