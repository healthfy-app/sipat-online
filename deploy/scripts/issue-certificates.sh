#!/usr/bin/env bash
# Issues or widens the Let's Encrypt certificate "sipat-online".
#
# CERTIFICATE_MODE=dns-cloudflare (DNS of TENANT_BASE_DOMAIN on Cloudflare): a wildcard
# certificate, TENANT_BASE_DOMAIN + *.TENANT_BASE_DOMAIN, by DNS-01. Every company has HTTPS
# the moment it is created, with no wait for the next run of the timer. On 2026-12-16 the
# first portal bought on the site opened "Not secure" for some minutes because of that wait.
# The token (CLOUDFLARE_DNS_API_TOKEN: Zone > DNS > Edit on that zone only) is written to
# /etc/letsencrypt/cloudflare.ini, which certbot reads now and on every renewal.
#
# CERTIFICATE_MODE=http01 (no DNS API: sslip.io or plain DNS records): the certificate
# covers PLATFORM_HOST plus <key>.<TENANT_BASE_DOMAIN> of every active company in the
# database. The systemd timer (deploy/systemd/sipat-certificates.timer) runs it every
# 10 minutes and a company created in the operation gets HTTPS a few minutes later.
#
# Both modes only call Let's Encrypt when the list of hosts changed, so it is safe to run
# often. Renewal of an unchanged list is done by `certbot renew` (sipat-certbot-renew.timer).
#
# Settings come from deploy/.env.production:
#   CERTIFICATE_MODE  http01 or dns-cloudflare = this script; anything else (dns-azure, manual) = do nothing.
#   PLATFORM_HOST, TENANT_BASE_DOMAIN  hosts of the platform.
#   ASPIRE_HOST       optional host of the Aspire Dashboard page.
#   SITE_HOST         optional host of the public site (src/Site).
#   ACME_EMAIL        optional e-mail for expiry notices of Let's Encrypt.
#   CLOUDFLARE_DNS_API_TOKEN  with dns-cloudflare: the Cloudflare token that writes the challenge records.
# Run as root on the VM, from anywhere.
set -euo pipefail

app_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
env_file="$app_dir/deploy/.env.production"
compose=(docker compose --env-file "$env_file" -f "$app_dir/deploy/compose.production.yaml")
certbot_bin="${CERTBOT:-/opt/certbot/bin/certbot}"
webroot=/var/www/certbot
live_dir=/etc/letsencrypt/live/sipat-online
cloudflare_ini="${CLOUDFLARE_INI:-/etc/letsencrypt/cloudflare.ini}"

SETTINGS_FILE="$env_file"
# shellcheck source=deploy/scripts/read-setting.sh
. "$app_dir/deploy/scripts/read-setting.sh"

mode="$(read_setting CERTIFICATE_MODE)"
if [ "$mode" != "http01" ] && [ "$mode" != "dns-cloudflare" ]; then
  echo "CERTIFICATE_MODE is '${mode:-empty}', not http01 nor dns-cloudflare: nothing to do."
  exit 0
fi

platform_host="$(read_setting PLATFORM_HOST | tr '[:upper:]' '[:lower:]')"
base_domain="$(read_setting TENANT_BASE_DOMAIN | tr '[:upper:]' '[:lower:]')"
acme_email="$(read_setting ACME_EMAIL)"
: "${platform_host:?PLATFORM_HOST is empty in deploy/.env.production}"
: "${base_domain:?TENANT_BASE_DOMAIN is empty in deploy/.env.production}"

host_pattern='^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'
other_hosts="$platform_host"
aspire_host="$(read_setting ASPIRE_HOST | tr '[:upper:]' '[:lower:]')"
if [[ "$aspire_host" =~ $host_pattern ]]; then
  other_hosts="$other_hosts"$'\n'"$aspire_host"
fi
site_host="$(read_setting SITE_HOST | tr '[:upper:]' '[:lower:]')"
if [[ "$site_host" =~ $host_pattern ]]; then
  other_hosts="$other_hosts"$'\n'"$site_host"
fi

if [ "$mode" = "dns-cloudflare" ]; then
  # the wildcard covers every company and any other host one label under the base domain. Let's Encrypt refuses a
  # name the wildcard already covers, so only the hosts outside it are added
  wanted="$base_domain"$'\n'"*.$base_domain"
  while IFS= read -r host; do
    [ -n "$host" ] || continue
    [ "$host" = "$base_domain" ] && continue
    case "$host" in
      *."$base_domain")
        label="${host%."$base_domain"}"
        [[ "$label" == *.* ]] || continue
        ;;
    esac
    wanted="$wanted"$'\n'"$host"
  done <<< "$other_hosts"
else
  # active company keys. A query that fails is NOT "no companies": with a certificate already in place the script
  # leaves it alone and tries again on the next run. On 2026-11-28 a busy database made the query fail and the
  # certificate was reissued with the platform host only, taking every company off HTTPS until the next run.
  # Only on the very first run (no certificate yet) a database that is not up means "only the platform host".
  if ! keys="$("${compose[@]}" exec -T postgres sh -c \
    'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -t -A -c "select lower(\"Key\") from tenancy.\"Tenants\" where \"IsActive\" order by 1"' \
    2>/dev/null)"; then
    if [ -s "$live_dir/fullchain.pem" ]; then
      echo "Could not read the companies from the database: keeping the current certificate."
      exit 0
    fi
    keys=""
  fi

  wanted="$other_hosts"
  while IFS= read -r key; do
    # only plain DNS labels, never something that could become an argument
    if [[ "$key" =~ ^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$ ]]; then
      wanted="$wanted"$'\n'"$key.$base_domain"
    fi
  done <<< "$keys"
fi
wanted="$(printf '%s\n' "$wanted" | sed '/^$/d' | sort -u)"

current=""
if [ -s "$live_dir/fullchain.pem" ]; then
  current="$(openssl x509 -in "$live_dir/fullchain.pem" -noout -ext subjectAltName 2>/dev/null \
    | tr ',' '\n' | sed -n 's/^ *DNS://p' | sort -u)"
fi

if [ -n "$current" ] && [ "$current" = "$wanted" ]; then
  echo "Certificate already covers: $(echo "$wanted" | tr '\n' ' ')"
  exit 0
fi

domain_args=()
while IFS= read -r host; do
  domain_args+=(-d "$host")
done <<< "$wanted"

email_args=(--register-unsafely-without-email)
if [ -n "$acme_email" ]; then
  email_args=(--email "$acme_email")
fi

if [ "$mode" = "dns-cloudflare" ]; then
  token="$(read_setting CLOUDFLARE_DNS_API_TOKEN)"
  if [ -z "$token" ]; then
    echo "CERTIFICATE_MODE=dns-cloudflare needs CLOUDFLARE_DNS_API_TOKEN in deploy/.env.production." >&2
    exit 1
  fi
  # prepare-vm.sh installs the plugin; a VM prepared before it gets it here
  pip_bin="$(dirname "$certbot_bin")/pip"
  "$pip_bin" show --quiet certbot-dns-cloudflare > /dev/null 2>&1 || "$pip_bin" install --quiet certbot-dns-cloudflare
  (umask 077 && printf 'dns_cloudflare_api_token = %s\n' "$token" > "$cloudflare_ini.new")
  mv "$cloudflare_ini.new" "$cloudflare_ini"
  auth_args=(--dns-cloudflare --dns-cloudflare-credentials "$cloudflare_ini" --dns-cloudflare-propagation-seconds 30)
else
  install -d -m 0755 "$webroot"
  auth_args=(--webroot -w "$webroot")
fi

echo "Requesting certificate for: $(echo "$wanted" | tr '\n' ' ')"
"$certbot_bin" certonly --non-interactive --agree-tos "${email_args[@]}" \
  "${auth_args[@]}" --cert-name sipat-online "${domain_args[@]}"

# the web container picks HTTP or HTTPS when it starts: restart it on the first certificate, reload afterwards
if "${compose[@]}" exec -T web grep -q 'listen 443' /etc/nginx/conf.d/default.conf 2>/dev/null; then
  "${compose[@]}" exec -T web nginx -s reload
else
  "${compose[@]}" restart web
fi
echo "Certificate ready."
