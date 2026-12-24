# The Libras avatar (VLibras, Governo Federal and UFPB, LGPL-3.0), served by us: its own small service, apart from the
# site, as the video player is its own package. It changes only when the revision below or a file of this folder
# changes, so a deploy sends it to the VM once and then leaves it alone (deploy/scripts/deploy-vm.sh).
#
# Nothing of VLibras is kept in this repository: the build takes the seven files of the avatar from the official
# repository at one fixed revision and refuses any that is not exactly the file we checked (avatar.sha256).
ARG VLIBRAS_REVISION=5710cf063677e975ed076a302831bb7be7608f42

FROM --platform=$BUILDPLATFORM alpine:3.22 AS avatar
ARG VLIBRAS_REVISION
RUN apk add --no-cache curl
WORKDIR /avatar
COPY avatar.sha256 /tmp/avatar.sha256
RUN set -eu; \
    base="https://raw.githubusercontent.com/spbgovbr-vlibras/vlibras-web-browsers/$VLIBRAS_REVISION"; \
    for file in public/unity/index.html public/unity/unity-loader.js public/unity/playerweb.data.unityweb \
        public/unity/playerweb.wasm.code.unityweb public/unity/playerweb.wasm.framework.unityweb \
        src/player/unity/index.js src/player/unity/playerweb.json LICENSE; do \
      curl --fail --silent --show-error --location --retry 5 --retry-delay 3 --output "$(basename "$file")" "$base/$file"; \
    done; \
    sha256sum -c /tmp/avatar.sha256; \
    # the address of the files carries the revision: a new avatar is never mistaken for the old one in a browser
    sed -i "s/__APP_VERSION__/$(printf '%s' "$VLIBRAS_REVISION" | cut -c1-12)/" index.js; \
    printf '%s\n' "$VLIBRAS_REVISION" > revision.txt

FROM nginx:1.30-alpine
COPY nginx.conf /etc/nginx/nginx.conf
COPY sign.conf /etc/nginx/libras-sign.conf
COPY --from=avatar /avatar/ /usr/share/nginx/html/libras/avatar/
# ours: keeps each sign in the browser the first time the avatar asks for it (see the file)
COPY sinais-sw.js /usr/share/nginx/html/libras/avatar/sinais-sw.js
RUN rm -rf /etc/nginx/conf.d/default.conf /usr/share/nginx/html/index.html /usr/share/nginx/html/50x.html \
    && mkdir -p /var/cache/libras/sinais \
    && chown -R nginx:nginx /var/cache/libras \
    && nginx -t
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --retries=3 CMD wget --quiet --tries=1 --spider http://127.0.0.1:8080/health || exit 1
