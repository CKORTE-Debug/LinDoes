# Test-only images for the CI update and rollback test. Never published.
# TEST_VERSION=update: a healthy newer image. TEST_VERSION=broken: fails a required health check.
ARG BASE_IMAGE=localhost/lindoes-desktop:ci
FROM ${BASE_IMAGE}
ARG TEST_VERSION=update
RUN echo "${TEST_VERSION}" > /usr/lib/lindoes/test-version && \
    if [ "${TEST_VERSION}" = broken ]; then \
        printf '#!/usr/bin/bash\necho "LinDoes: deliberately broken test image"\nexit 1\n' > /etc/greenboot/check/required.d/99-lindoes-broken-test.sh && \
        chmod 0755 /etc/greenboot/check/required.d/99-lindoes-broken-test.sh; \
    fi
RUN bootc container lint
