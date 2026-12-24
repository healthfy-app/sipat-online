#!/usr/bin/env bash
# Deploys the current checkout to a VM: prepares a bare Ubuntu/Debian VM (prepare-vm.sh),
# builds the two images HERE (the VM never builds), copies them and the deploy/ folder over
# SSH, writes deploy/.env.production on the VM from the environment variables below, runs
# db-init, starts postgres, api and web, issues the HTTPS certificate (CERTIFICATE_MODE=http01),
# turns the daily backup to R2 on (R2_BACKUP_BUCKET) and checks https://PLATFORM_HOST/health/ready.
#
# Moving to another VM: point DEPLOY_HOST at it and deploy once with RESTORE_BACKUP=latest
# (restore-on-new-vm.sh loads the last backup into the new, empty database). See deploy/PIPELINE-VM.md.
#
# The same script runs in GitHub Actions (.github/workflows/deploy-vm.yml, values from the
# GitHub environment) and from a workstation (values exported in the shell). See deploy/PIPELINE-VM.md.
#
# Required: DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_SSH_KEY_FILE DEPLOY_KNOWN_HOSTS_FILE
#           POSTGRES_PASSWORD PLATFORM_OPERATOR_LOGIN_IDENTIFIER
#           TENANT_BASE_DOMAIN PLATFORM_HOST: required with a domain of our own; when both are empty
#           and DEPLOY_HOST is an IPv4, they become <ip-with-dashes>.sslip.io and ops.<that> (dev)
# Optional: PLATFORM_OPERATOR_DISPLAY_NAME PLATFORM_OPERATOR_PASSWORD (first deploy only)
#           PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER PLATFORM_OPERATOR_2_DISPLAY_NAME PLATFORM_OPERATOR_2_PASSWORD
#           (a second owner; the password is only read while that account does not exist)
#           CERTIFICATE_MODE (http01|dns-cloudflare|dns-azure|manual) ACME_EMAIL DEPLOY_ENVIRONMENT IMAGE_TAG
#           CLOUDFLARE_DNS_API_TOKEN (with dns-cloudflare: token with Zone > DNS > Edit on TENANT_BASE_DOMAIN only;
#           the certificate is then the wildcard *.TENANT_BASE_DOMAIN and a new company has HTTPS at once)
#           DEPLOY_PLATFORM (linux/amd64 default; linux/arm64 for Azure *p* sizes such as B2pts_v2)
#           VIDEO_STORAGE_PROVIDER (File|R2) R2_SERVICE_URL R2_VIDEO_BUCKET R2_ACCESS_KEY_ID
#           R2_SECRET_ACCESS_KEY R2_DIRECT_UPLOAD OTEL_EXPORTER_OTLP_ENDPOINT OTEL_EXPORTER_OTLP_HEADERS
#           PAYMENT_VAULT_KEY (32 random bytes in base64: seals the Asaas account the operation connects; without it the site does not charge)
#           ASPIRE_DASHBOARD (true: Aspire Dashboard on the VM receives the telemetry; wins over OTEL_*)
#           ASPIRE_BROWSER_TOKEN (login of the page; with it the page is at https://ASPIRE_HOST,
#           default aspire.<TENANT_BASE_DOMAIN>; without it, SSH tunnel only)
#           IMAGES_SIGNATURE (cosign: sign the images with the OIDC identity of GitHub Actions and check it on
#           the VM) IMAGES_SIGNER_IDENTITY (the signing workflow, set by deploy-vm.yml)
#           ALLOW_UNSIGNED_IMAGES (true: production takes images built outside Actions; emergencies only)
#           R2_BACKUP_BUCKET R2_BACKUP_ACCESS_KEY_ID R2_BACKUP_SECRET_ACCESS_KEY (the key falls back to
#           R2_ACCESS_KEY_ID/R2_SECRET_ACCESS_KEY, for a key that can also write the backup bucket)
#           RESTORE_BACKUP (latest | sipat-online-YYYYMMDD-HHMMSS.dump: only on a new, empty VM)
#           VIDEO_COPY (true, with R2: the VM keeps a copy of the videos of the bucket for contingency, brought up
#           to date every night and after each deploy; see deploy/scripts/copy-videos.sh)
#           VIDEO_COPY_MIN_FREE_GB (free space the disk keeps after that copy; default 10)
#           VIDEO_COPY_PATH (folder of that copy on the VM; default /var/lib/sipat-online/video-copy)
#           LOGIN_PER_ADDRESS_PER_MINUTE (sign-ins a minute from one internet address; default 1200)
#           TRUSTED_PROXY_NETWORK (CIDR of a proxy in front of the VM; empty = only our own nginx is believed)
#           SITE_HOST (host of the public site, src/Site, in a container of its own; outside production it is the
#           TENANT_BASE_DOMAIN itself when empty, and production has no site without it)
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

# without a domain of our own the hosts follow the IP: a new VM only changes DEPLOY_HOST
if [ -z "${TENANT_BASE_DOMAIN:-}" ] && [ -z "${PLATFORM_HOST:-}" ] \
    && [[ "${DEPLOY_HOST:-}" =~ ^[0-9]{1,3}(\.[0-9]{1,3}){3}$ ]]; then
  TENANT_BASE_DOMAIN="${DEPLOY_HOST//./-}.sslip.io"
  PLATFORM_HOST="ops.$TENANT_BASE_DOMAIN"
  echo "Hosts from DEPLOY_HOST: $PLATFORM_HOST and <company>.$TENANT_BASE_DOMAIN"
fi
for name in DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_SSH_KEY_FILE DEPLOY_KNOWN_HOSTS_FILE \
            TENANT_BASE_DOMAIN PLATFORM_HOST POSTGRES_PASSWORD PLATFORM_OPERATOR_LOGIN_IDENTIFIER; do
  if [ -z "${!name:-}" ]; then
    echo "Missing setting: $name" >&2
    exit 1
  fi
done
if ! [[ "$DEPLOY_APP_PATH" =~ ^/[A-Za-z0-9._/-]+$ ]]; then
  echo "DEPLOY_APP_PATH must be an absolute path." >&2
  exit 1
fi
restore="${RESTORE_BACKUP:-}"
if [ -n "$restore" ] && [ "$restore" != "latest" ] && ! [[ "$restore" =~ ^sipat-online-[0-9]{8}-[0-9]{6}\.dump$ ]]; then
  echo "RESTORE_BACKUP must be 'latest' or a name like sipat-online-20261127-030000.dump." >&2
  exit 1
fi
if [ -n "$restore" ] && [ -z "${R2_BACKUP_BUCKET:-}" ]; then
  echo "RESTORE_BACKUP needs R2_BACKUP_BUCKET: that is where the backups are." >&2
  exit 1
fi

environment="${DEPLOY_ENVIRONMENT:-dev}"
if [ "$environment" = "production" ] && [ "${IMAGES_SIGNATURE:-}" != "cosign" ] && [ "${ALLOW_UNSIGNED_IMAGES:-}" != "true" ]; then
  echo "Production only takes images signed by GitHub Actions (merge to main, or Actions -> Deploy production)." >&2
  echo "In an emergency, ALLOW_UNSIGNED_IMAGES=true deploys from this machine without a signature." >&2
  exit 1
fi
# The public site answers at SITE_HOST. Outside production it answers by default at the base domain itself, the way
# sipatonline.com will (on the dev VM: https://<ip-with-dashes>.sslip.io); production gets it only with SITE_HOST set.
site_host="$(printf '%s' "${SITE_HOST:-}" | tr '[:upper:]' '[:lower:]')"
if [ -z "$site_host" ] && [ "$environment" != "production" ]; then
  site_host="$(printf '%s' "$TENANT_BASE_DOMAIN" | tr '[:upper:]' '[:lower:]')"
fi
if [ -n "$site_host" ] && ! [[ "$site_host" =~ ^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$ ]]; then
  echo "SITE_HOST must be a plain host name, like sipatonline.com (it has '$site_host')." >&2
  exit 1
fi
tag="${IMAGE_TAG:-$(git rev-parse --short=12 HEAD)}"
# the Libras avatar is an image of its own, named after the files it is made of: the same files, the same name
libras_tag="$(cat src/Web/SipatLibras/Dockerfile src/Web/SipatLibras/nginx.conf src/Web/SipatLibras/sign.conf src/Web/SipatLibras/avatar.sha256 src/Web/SipatLibras/sinais-sw.js | sha256sum | cut -c1-12)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

ssh_options=(-i "$DEPLOY_SSH_KEY_FILE" -o BatchMode=yes -o StrictHostKeyChecking=yes
             -o UserKnownHostsFile="$DEPLOY_KNOWN_HOSTS_FILE" -o ServerAliveInterval=30)
target="$DEPLOY_USER@$DEPLOY_HOST"
remote() { ssh "${ssh_options[@]}" "$target" "$@"; }

echo "==> Environment file"
provider="${VIDEO_STORAGE_PROVIDER:-File}"
if [ "$provider" = "R2" ] && { [ -z "${R2_SERVICE_URL:-}" ] || [ -z "${R2_VIDEO_BUCKET:-}" ] \
    || [ -z "${R2_ACCESS_KEY_ID:-}" ] || [ -z "${R2_SECRET_ACCESS_KEY:-}" ]; }; then
  if [ "$environment" = "production" ]; then
    # in production a silent fallback would leave new uploads only on the VM disk
    echo "VIDEO_STORAGE_PROVIDER=R2 but the R2 settings are incomplete. Production does not fall back to File." >&2
    exit 1
  fi
  echo "WARNING: VIDEO_STORAGE_PROVIDER=R2 but the R2 settings are incomplete; videos stay on the VM volume (File)." >&2
  [ -n "${GITHUB_ACTIONS:-}" ] && echo "::warning::R2 settings incomplete; this deploy uses File video storage."
  provider=File
fi

env_file="$work/env.production"
(umask 077 && : > "$env_file")
put() {
  # one line per value: a line break would let a value add settings of its own
  case "$2" in *$'\n'*|*$'\r'*) echo "$1 has a line break" >&2; exit 1;; esac
  printf '%s=%s\n' "$1" "$2" >> "$env_file"
}
# A value that may hold any character goes in single quotes: compose reads a $ in it as a variable otherwise, cuts the
# value short and writes the piece it took for a name in the log of the deploy. What the quotes cannot hold is refused.
put_secret() {
  case "$2" in *"'"*|*\\) echo "$1 cannot have a single quote (') nor end in a backslash." >&2; exit 1;; esac
  put "$1" "'$2'"
}
put POSTGRES_DB sipat_online
put POSTGRES_USER sipat_online
put_secret POSTGRES_PASSWORD "$POSTGRES_PASSWORD"
put TENANT_BASE_DOMAIN "$TENANT_BASE_DOMAIN"
put PLATFORM_HOST "$PLATFORM_HOST"
put PLATFORM_OPERATOR_LOGIN_IDENTIFIER "$PLATFORM_OPERATOR_LOGIN_IDENTIFIER"
put PLATFORM_OPERATOR_DISPLAY_NAME "${PLATFORM_OPERATOR_DISPLAY_NAME:-$PLATFORM_OPERATOR_LOGIN_IDENTIFIER}"
# only read while the account does not exist (first deploy)
put_secret PLATFORM_OPERATOR_PASSWORD "${PLATFORM_OPERATOR_PASSWORD:-}"
if [ -n "${PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER:-}" ]; then
  # a second owner of the platform, created like the first one
  put PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER "$PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER"
  put PLATFORM_OPERATOR_2_DISPLAY_NAME "${PLATFORM_OPERATOR_2_DISPLAY_NAME:-$PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER}"
  put_secret PLATFORM_OPERATOR_2_PASSWORD "${PLATFORM_OPERATOR_2_PASSWORD:-}"
fi
put SIPAT_API_IMAGE "sipat-online-api:$tag"
put SIPAT_WEB_IMAGE "sipat-online-web:$tag"
put SIPAT_LIBRAS_IMAGE "sipat-online-libras:$libras_tag"
if [ -n "$site_host" ]; then
  # read by compose (the site container and the web container's route to it) and by issue-certificates.sh
  put SITE_HOST "$site_host"
  put SIPAT_SITE_IMAGE "sipat-online-site:$tag"
  # the site of the dev VM is a copy: search engines keep only the one in production
  if [ "$environment" = "production" ]; then
    put SITE_INDEXED true
  fi
fi
put CERTIFICATE_MODE "${CERTIFICATE_MODE:-manual}"
put ACME_EMAIL "${ACME_EMAIL:-}"
if [ "${CERTIFICATE_MODE:-}" = "dns-cloudflare" ]; then
  if [ -z "${CLOUDFLARE_DNS_API_TOKEN:-}" ]; then
    echo "CERTIFICATE_MODE=dns-cloudflare needs CLOUDFLARE_DNS_API_TOKEN." >&2
    exit 1
  fi
  # read by issue-certificates.sh, which writes it to /etc/letsencrypt/cloudflare.ini for certbot
  put CLOUDFLARE_DNS_API_TOKEN "$CLOUDFLARE_DNS_API_TOKEN"
fi
put VIDEO_STORAGE_PROVIDER "$provider"
if [ "$provider" = "R2" ]; then
  put R2_SERVICE_URL "$R2_SERVICE_URL"
  put R2_ACCESS_KEY_ID "$R2_ACCESS_KEY_ID"
  put R2_SECRET_ACCESS_KEY "$R2_SECRET_ACCESS_KEY"
  put R2_VIDEO_BUCKET "$R2_VIDEO_BUCKET"
  put R2_DIRECT_UPLOAD "${R2_DIRECT_UPLOAD:-false}"
fi
# read by deploy/scripts/backup-postgres.sh: without it here, every deploy would switch the daily backup off
if [ -n "${R2_BACKUP_BUCKET:-}" ]; then
  backup_key_id="${R2_BACKUP_ACCESS_KEY_ID:-${R2_ACCESS_KEY_ID:-}}"
  backup_secret="${R2_BACKUP_SECRET_ACCESS_KEY:-${R2_SECRET_ACCESS_KEY:-}}"
  if [ -z "${R2_SERVICE_URL:-}" ] || [ -z "$backup_key_id" ] || [ -z "$backup_secret" ]; then
    echo "R2_BACKUP_BUCKET needs R2_SERVICE_URL and an R2 key (R2_BACKUP_ACCESS_KEY_ID/R2_BACKUP_SECRET_ACCESS_KEY)." >&2
    exit 1
  fi
  put R2_BACKUP_BUCKET "$R2_BACKUP_BUCKET"
  [ "$provider" = "R2" ] || put R2_SERVICE_URL "$R2_SERVICE_URL"
  # rclone reads the key from here (deploy/scripts/r2-backup-env.sh): a new VM needs no `rclone config`
  put R2_BACKUP_ACCESS_KEY_ID "$backup_key_id"
  put R2_BACKUP_SECRET_ACCESS_KEY "$backup_secret"
fi
# subtitles (Whisper on Cloudflare Workers AI): off without the account and the token; CAPTIONS_AUTO=true also captions
# the whole library, slowly, besides the videos asked for in the library
if [ -n "${CAPTIONS_CLOUDFLARE_ACCOUNT_ID:-}" ] && [ -n "${CAPTIONS_CLOUDFLARE_API_TOKEN:-}" ]; then
  put CAPTIONS_CLOUDFLARE_ACCOUNT_ID "$CAPTIONS_CLOUDFLARE_ACCOUNT_ID"
  put CAPTIONS_CLOUDFLARE_API_TOKEN "$CAPTIONS_CLOUDFLARE_API_TOKEN"
  put CAPTIONS_AUTO "${CAPTIONS_AUTO:-false}"
fi
# the e-mail of each quote of the site (RAFA-0004): off without the SMTP host and who gets it; the quotes are kept anyway
if [ -n "${QUOTE_MAIL_HOST:-}" ] && [ -n "${QUOTE_MAIL_TO:-}" ]; then
  put QUOTE_MAIL_HOST "$QUOTE_MAIL_HOST"
  put QUOTE_MAIL_PORT "${QUOTE_MAIL_PORT:-587}"
  put QUOTE_MAIL_USER "${QUOTE_MAIL_USER:-}"
  put_secret QUOTE_MAIL_PASSWORD "${QUOTE_MAIL_PASSWORD:-}"
  put QUOTE_MAIL_FROM "${QUOTE_MAIL_FROM:-}"
  put QUOTE_MAIL_TO "$QUOTE_MAIL_TO"
fi
# the key that seals the payment account (Asaas) in the database: without it the site sells by quote and WhatsApp. Changing
# it makes the account unreadable, and the operation connects it again.
if [ -n "${PAYMENT_VAULT_KEY:-}" ]; then
  if ! [[ "$PAYMENT_VAULT_KEY" =~ ^[A-Za-z0-9+/]{43}=$ ]]; then
    echo "PAYMENT_VAULT_KEY must be 32 random bytes in base64 (openssl rand -base64 32)." >&2
    exit 1
  fi
  put PAYMENT_VAULT_KEY "$PAYMENT_VAULT_KEY"
fi
if [ "${VIDEO_COPY:-}" = "true" ]; then
  if [ "$provider" != "R2" ]; then
    echo "VIDEO_COPY=true only makes sense with VIDEO_STORAGE_PROVIDER=R2: with File the videos already live on the VM." >&2
    exit 1
  fi
  # read by deploy/scripts/copy-videos.sh and by the step below that turns its timer on
  put VIDEO_COPY true
  if [ -n "${VIDEO_COPY_MIN_FREE_GB:-}" ]; then
    if ! [[ "$VIDEO_COPY_MIN_FREE_GB" =~ ^[0-9]+$ ]]; then
      echo "VIDEO_COPY_MIN_FREE_GB must be a whole number of gigabytes." >&2
      exit 1
    fi
    put VIDEO_COPY_MIN_FREE_GB "$VIDEO_COPY_MIN_FREE_GB"
  fi
fi
# set apart from VIDEO_COPY: the api container reads the folder whether the copy is being kept up or not
if [ -n "${VIDEO_COPY_PATH:-}" ]; then
  if ! [[ "$VIDEO_COPY_PATH" =~ ^/[A-Za-z0-9._-]+(/[A-Za-z0-9._-]+)*$ ]]; then
    echo "VIDEO_COPY_PATH must be an absolute path of its own (never the root of the disk)." >&2
    exit 1
  fi
  put VIDEO_COPY_PATH "$VIDEO_COPY_PATH"
fi
if [ -n "${LOGIN_PER_ADDRESS_PER_MINUTE:-}" ]; then
  if ! [[ "$LOGIN_PER_ADDRESS_PER_MINUTE" =~ ^[1-9][0-9]{0,8}$ ]]; then
    echo "LOGIN_PER_ADDRESS_PER_MINUTE must be a whole number above zero." >&2
    exit 1
  fi
  put LOGIN_PER_ADDRESS_PER_MINUTE "$LOGIN_PER_ADDRESS_PER_MINUTE"
fi
if [ -n "${TRUSTED_PROXY_NETWORK:-}" ]; then
  if ! [[ "$TRUSTED_PROXY_NETWORK" =~ ^[0-9a-fA-F.:]+/[0-9]{1,3}$ ]]; then
    echo "TRUSTED_PROXY_NETWORK must be a network, like 10.0.0.0/8." >&2
    exit 1
  fi
  put TRUSTED_PROXY_NETWORK "$TRUSTED_PROXY_NETWORK"
fi
if [ "${ASPIRE_DASHBOARD:-}" = "true" ]; then
  # the API sends its telemetry to the Aspire Dashboard container on the VM (compose service aspire-dashboard)
  put ASPIRE_DASHBOARD true
  put OTEL_EXPORTER_OTLP_ENDPOINT "http://aspire-dashboard:18889"
  put OTEL_EXPORTER_OTLP_PROTOCOL grpc
  put OTEL_SERVICE_NAME "sipat-online-api-$environment"
  # the public page (https://aspire.<TENANT_BASE_DOMAIN>) only with a token: without one, SSH tunnel only
  if [ -n "${ASPIRE_BROWSER_TOKEN:-}" ]; then
    put_secret ASPIRE_BROWSER_TOKEN "$ASPIRE_BROWSER_TOKEN"
    put ASPIRE_HOST "${ASPIRE_HOST:-aspire.$TENANT_BASE_DOMAIN}"
  fi
elif [ -n "${OTEL_EXPORTER_OTLP_ENDPOINT:-}" ]; then
  put OTEL_EXPORTER_OTLP_ENDPOINT "$OTEL_EXPORTER_OTLP_ENDPOINT"
  put_secret OTEL_EXPORTER_OTLP_HEADERS "${OTEL_EXPORTER_OTLP_HEADERS:-}"
  put OTEL_SERVICE_NAME "sipat-online-api-$environment"
fi
echo "$(wc -l < "$env_file") settings; video storage: $provider; images: $tag"

platform="${DEPLOY_PLATFORM:-linux/amd64}"
# The version people see on the login screen. The VERSION file holds the version of the first deploy after it changed
# (changed by hand, in a PR: 1.1.0, 2.0.0...); each later merge into the deployed branch adds 1 to the last number.
# Counted on the first-parent line (one merge = one step) since the commit that last changed VERSION.
# Outside production the environment follows it.
if [ -z "${APP_VERSION:-}" ]; then
  base="$(tr -d '[:space:]' < VERSION)"
  if ! [[ "$base" =~ ^([0-9]+\.[0-9]+)\.([0-9]+)$ ]]; then
    echo "The VERSION file must be MAJOR.MINOR.PATCH, like 1.0.0 (it has '$base')." >&2
    exit 1
  fi
  since="$(git log -1 --format=%cI -- VERSION)"
  steps="$(git rev-list --count --first-parent --since="$since" HEAD)"
  [ "$steps" -gt 0 ] || steps=1
  APP_VERSION="${BASH_REMATCH[1]}.$((BASH_REMATCH[2] + steps - 1))"
fi
version="$APP_VERSION"
[ "$environment" = "production" ] || version="$version-$environment"
if ! [[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9A-Za-z.-]+$ ]]; then
  echo "The version '$version' is not MAJOR.MINOR.PATCH: check the VERSION file." >&2
  exit 1
fi
echo "==> Build images ($platform), version $version"
docker buildx build --load --platform "$platform" --file Dockerfile --tag "sipat-online-api:$tag" .
docker buildx build --load --platform "$platform" --file deploy/nginx/Dockerfile --build-arg APP_VERSION="$version" --tag "sipat-online-web:$tag" .
images=("sipat-online-api:$tag" "sipat-online-web:$tag")
if [ -n "$site_host" ]; then
  docker buildx build --load --platform "$platform" --tag "sipat-online-site:$tag" src/Site
  images+=("sipat-online-site:$tag")
fi
# Libras goes to the VM once: while the VM has the image of this very avatar, it is neither built nor sent again
if remote "docker image inspect 'sipat-online-libras:$libras_tag'" > /dev/null 2>&1; then
  echo "Libras: the VM already has sipat-online-libras:$libras_tag"
else
  echo "==> Build the Libras image (sipat-online-libras:$libras_tag)"
  docker buildx build --load --platform "$platform" --tag "sipat-online-libras:$libras_tag" src/Web/SipatLibras
  images+=("sipat-online-libras:$libras_tag")
fi
docker save "${images[@]}" | gzip -1 > "$work/images.tar.gz"
echo "images: $(du -h "$work/images.tar.gz" | cut -f1)"

# Signature of the images (Sigstore, keyless): in GitHub Actions the workflow signs the package with its own identity
# (its OIDC token; no key to keep or leak, and the signature goes to the public Rekor log), and the VM checks it before
# loading anything. Production refuses a package without it, so it only takes images built by the workflow.
signer_identity=""
if [ "${IMAGES_SIGNATURE:-}" = "cosign" ]; then
  signer_identity="${IMAGES_SIGNER_IDENTITY:-}"
  if ! [[ "$signer_identity" =~ ^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/\.github/workflows/[A-Za-z0-9_.-]+@refs/heads/[A-Za-z0-9_./-]+$ ]]; then
    echo "IMAGES_SIGNER_IDENTITY must be the workflow that signs: https://github.com/<owner>/<repo>/.github/workflows/<file>@refs/heads/<branch>." >&2
    exit 1
  fi
  echo "==> Sign images ($signer_identity)"
  cosign sign-blob --yes --bundle "$work/images.sigstore.json" "$work/images.tar.gz" > /dev/null
  if [ -n "${GITHUB_OUTPUT:-}" ]; then
    # for the build provenance attestation of the workflow
    echo "images_digest=sha256:$(sha256sum "$work/images.tar.gz" | cut -d' ' -f1)" >> "$GITHUB_OUTPUT"
  fi
fi

echo "==> Prepare $DEPLOY_HOST"
# its own SSH session: the docker group it may add only counts from the next login
remote "sudo bash -s -- '$DEPLOY_APP_PATH' '$DEPLOY_USER'" < deploy/scripts/prepare-vm.sh

# the release that is running is kept before the new one is written over it: deploy/scripts/rollback.sh goes back to it
remote "bash -s -- '$DEPLOY_APP_PATH' 'sipat-online-api:$tag'" < deploy/scripts/keep-release.sh

echo "==> Copy release to $DEPLOY_HOST"
remote "mkdir -p '$DEPLOY_APP_PATH/deploy'"
tar --create --gzip --exclude=deploy/terraform --exclude=deploy/cloudflare --exclude='deploy/.env*' deploy \
  | remote "tar --extract --gzip --directory '$DEPLOY_APP_PATH'"
remote "umask 077 && cat > '$DEPLOY_APP_PATH/deploy/.env.production'" < "$env_file"
remote "cat > /tmp/sipat-online-images.tar.gz" < "$work/images.tar.gz"
if [ -n "$signer_identity" ]; then
  remote "cat > /tmp/sipat-online-images.sigstore.json" < "$work/images.sigstore.json"
fi

# the new release does not answer: the one before it comes back by itself, and the deploy still fails
go_back() {
  local outcome="the VM went back to the one before it"
  remote "bash -s -- '$DEPLOY_APP_PATH'" < deploy/scripts/rollback.sh \
    || outcome="the VM could not go back to the one before it, and needs a look"
  echo "The new release does not answer: $outcome." >&2
  [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error::The new release does not answer: $outcome."
  exit 1
}

echo "==> Start the stack"
# how far it went is read from what it printed, below: a step that fails here ends the remote script, not this one
remote "bash -s -- '$DEPLOY_APP_PATH' '$restore' '$signer_identity'" <<'REMOTE' | tee "$work/remote.log" || true
set -euo pipefail
cd "$1"
restore="$2"
signer="$3"
chmod 0755 deploy/scripts/*.sh
if [ -n "$signer" ]; then
  # nothing is loaded unless the package is exactly what that workflow signed
  if ! cosign verify-blob --bundle /tmp/sipat-online-images.sigstore.json \
      --certificate-identity "$signer" \
      --certificate-oidc-issuer https://token.actions.githubusercontent.com \
      /tmp/sipat-online-images.tar.gz; then
    rm -f /tmp/sipat-online-images.tar.gz /tmp/sipat-online-images.sigstore.json
    echo "The signature of the images does not check out: nothing was changed on this VM." >&2
    exit 1
  fi
  echo "Images signed by $signer"
fi
gunzip -c /tmp/sipat-online-images.tar.gz | docker load
rm -f /tmp/sipat-online-images.tar.gz /tmp/sipat-online-images.sigstore.json

compose=(docker compose --env-file deploy/.env.production --file deploy/compose.production.yaml)
"${compose[@]}" up -d --no-build --wait postgres
if [ -n "$restore" ]; then
  # moving to a new VM: the data comes from the last backup, before db-init and the API touch the database
  deploy/scripts/restore-on-new-vm.sh "$restore" < /dev/null
fi
# -T and </dev/null: this script itself arrives on stdin, and "run" would swallow the rest of it
"${compose[@]}" --profile tools run --rm -T db-init < /dev/null
if grep -q '^ASPIRE_DASHBOARD=true$' deploy/.env.production; then
  "${compose[@]}" up -d aspire-dashboard
else
  "${compose[@]}" rm --stop --force aspire-dashboard
fi
# the log of a container goes away with it: the ones about to be replaced are kept first
deploy/scripts/keep-logs.sh "$1" < /dev/null || true
# the proxy only starts with the API healthy: one that never gets there leaves the site down, and one that keeps
# restarting would be waited for forever. Between the two marks, a failure takes the VM back to the release before
echo "SWAP-STARTED"
timeout 300 "${compose[@]}" up -d --no-build --remove-orphans api web
echo "SWAP-DONE"
# Libras is apart from the site: a trouble with it never stops a deploy (the player then uses the government's avatar)
"${compose[@]}" up -d --no-build libras || echo "Libras did not start: the site goes on without its own avatar." >&2
# the public site is apart from the platform too: a trouble with it never stops a deploy
if grep -q '^SITE_HOST=' deploy/.env.production; then
  "${compose[@]}" up -d --no-build site || echo "The public site did not start: the platform goes on without it." >&2
else
  "${compose[@]}" rm --stop --force site
fi

# HTTPS: issue now (wildcard by DNS-01, or the company hosts by HTTP-01) and keep the certificate up to date
for unit in sipat-certificates sipat-certbot-renew sipat-backup sipat-video-copy; do
  sudo install -m 0644 "deploy/systemd/$unit.service" "deploy/systemd/$unit.timer" /etc/systemd/system/
  sudo sed -i "s#/opt/sipat-online/app#$1#g" "/etc/systemd/system/$unit.service"
done
sudo systemctl daemon-reload
# renewal of the certificates in every mode (the Azure cloud-init installed an older copy of it)
sudo systemctl disable --now sipat-online-certbot-renew.timer 2>/dev/null || true
# and an older backup, to the VM's own disk: one that failed left an empty file and said nothing
sudo systemctl disable --now sipat-online-backup.timer 2>/dev/null || true
sudo systemctl enable --now sipat-certbot-renew.timer
if grep -q '^R2_BACKUP_BUCKET=' deploy/.env.production; then
  sudo systemctl enable --now sipat-backup.timer
  # a backup that fails only says so in the journal of this VM: each deploy looks at the last one. Never a reason to stop
  backup_result="$(systemctl show sipat-backup.service --property=Result --value 2>/dev/null || true)"
  backup_day="$(systemctl show sipat-backup.timer --property=LastTriggerUSec --value 2>/dev/null || true)"
  backup_time="$(date -d "${backup_day:-n/a}" +%s 2>/dev/null || true)"
  if [ -n "$backup_result" ] && [ "$backup_result" != "success" ]; then
    echo "BACKUP-WARNING the last backup of the database failed ($backup_result, ${backup_day:-day unknown})"
  elif [ -n "$backup_time" ] && [ "$backup_time" -lt "$(( $(date +%s) - 2 * 86400 ))" ]; then
    echo "BACKUP-WARNING the last backup of the database is more than 2 days old ($backup_day)"
  fi
else
  sudo systemctl disable --now sipat-backup.timer 2>/dev/null || true
fi
if grep -q '^VIDEO_COPY=true$' deploy/.env.production; then
  sudo systemctl enable --now sipat-video-copy.timer
  # the copy starts now, aside (it may take long the first time): the deploy does not wait for it, and a copy that
  # does not fit on the disk only fails its own unit (journalctl -u sipat-video-copy)
  sudo systemctl start --no-block sipat-video-copy.service
else
  sudo systemctl disable --now sipat-video-copy.timer 2>/dev/null || true
fi
if grep -qE '^CERTIFICATE_MODE=(http01|dns-cloudflare)$' deploy/.env.production; then
  # through systemd, so a run started by the timer and this one never call certbot at the same time;
  # "start" of a oneshot waits until it ends and fails the deploy when the certificate fails
  # on a failure the reason is in the unit's journal, not in this output: show it here, so the deploy log says why
  if ! sudo systemctl start sipat-certificates.service; then
    sudo journalctl -u sipat-certificates.service --since "-15 min" --no-pager -n 80 >&2 || true
    exit 1
  fi
  sudo systemctl enable --now sipat-certificates.timer
else
  sudo systemctl disable --now sipat-certificates.timer 2>/dev/null || true
fi

# our older images go; the ones of this release and of the release kept to go back to stay (deploy/scripts/rollback.sh)
keep="$( (cat deploy/.env.production; sudo cat releases/previous/deploy/.env.production 2> /dev/null || true) \
  | grep -E '^SIPAT_[A-Z]+_IMAGE=' | cut -d= -f2- | sort -u)"
for image in $(docker image ls --filter 'reference=sipat-online-*' --format '{{.Repository}}:{{.Tag}}' < /dev/null); do
  grep -qxF "$image" <<< "$keep" || docker image rm "$image" < /dev/null > /dev/null 2>&1 || true
done
docker image prune --force < /dev/null > /dev/null
"${compose[@]}" ps
echo "REMOTE-DONE"
REMOTE
if grep -q '^SWAP-STARTED$' "$work/remote.log" && ! grep -q '^SWAP-DONE$' "$work/remote.log"; then
  go_back
fi
# a remote command that reads stdin would end the script early with success: require the last line
if ! grep -q '^REMOTE-DONE$' "$work/remote.log"; then
  echo "The remote steps did not run to the end." >&2
  exit 1
fi
backup_warning="$(sed -n 's/^BACKUP-WARNING //p' "$work/remote.log")"
if [ -n "$backup_warning" ]; then
  echo "WARNING: $backup_warning. On the VM: journalctl -u sipat-backup" >&2
  [ -z "${GITHUB_ACTIONS:-}" ] || echo "::warning::$backup_warning. On the VM: journalctl -u sipat-backup"
fi

echo "==> Health check"
# the API's own answer, with the database asked: /health is the proxy's, and says healthy even with the API down
curl --fail --silent --show-error --retry 12 --retry-delay 10 --retry-all-errors "https://$PLATFORM_HOST/health/ready" || go_back
echo
echo "Operation portal: https://$PLATFORM_HOST"
if [ -n "$site_host" ]; then
  # the site is not the platform: when it does not answer, the deploy says so and still counts
  if curl --fail --silent --show-error --retry 6 --retry-delay 10 --retry-all-errors --output /dev/null "https://$site_host/"; then
    echo "Public site: https://$site_host"
  else
    echo "The public site does not answer at https://$site_host: the platform is up, the site needs a look." >&2
    [ -n "${GITHUB_ACTIONS:-}" ] && echo "::warning::The public site did not answer at https://$site_host."
  fi
fi
if [ -n "${GITHUB_OUTPUT:-}" ]; then
  echo "url=https://$PLATFORM_HOST" >> "$GITHUB_OUTPUT"
fi
