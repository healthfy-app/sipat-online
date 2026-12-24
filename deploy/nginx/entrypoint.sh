#!/bin/sh
set -eu

certificate=/etc/letsencrypt/live/sipat-online/fullchain.pem
private_key=/etc/letsencrypt/live/sipat-online/privkey.pem
aspire_config=/etc/nginx/conf.d/sipat-online-aspire.conf
site_config=/etc/nginx/conf.d/sipat-online-site.conf

rm -f "$aspire_config" "$site_config"
if [ -s "$certificate" ] && [ -s "$private_key" ]; then
    cp /etc/nginx/sipat-online-https.conf /etc/nginx/conf.d/default.conf

    # Aspire Dashboard page (ASPIRE_HOST, set by deploy-vm.sh with ASPIRE_DASHBOARD=true): only over HTTPS,
    # behind the dashboard's own browser token. A host that is not a plain DNS name is ignored.
    aspire_host="${ASPIRE_HOST:-}"
    if printf '%s' "$aspire_host" | grep -Eq '^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'; then
        cat > "$aspire_config" <<EOF
map \$http_upgrade \$aspire_connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 443 ssl;
    http2 on;
    server_name $aspire_host;

    ssl_certificate $certificate;
    ssl_certificate_key $private_key;
    ssl_protocols TLSv1.2 TLSv1.3;

    add_header Strict-Transport-Security "max-age=31536000" always;
    add_header X-Robots-Tag "noindex, nofollow" always;

    # resolved on each request: nginx still starts while the dashboard container is down
    resolver 127.0.0.11 valid=30s ipv6=off;
    set \$aspire_upstream http://aspire-dashboard:18888;

    location / {
        proxy_pass \$aspire_upstream;
        proxy_http_version 1.1;
        # the page is Blazor Server: it lives on a WebSocket
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection \$aspire_connection_upgrade;
        proxy_set_header Host \$host;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
        proxy_set_header X-Forwarded-Host \$host;
        # a redirect the dashboard builds with http:// stays on https
        proxy_redirect http://\$host/ https://\$host/;
        proxy_read_timeout 1h;
        proxy_buffering off;
    }
}
EOF
    fi

    # Public site (SITE_HOST, set by deploy-vm.sh): the site container (src/Site) answers for that host, only over
    # HTTPS. A host that is not a plain DNS name is ignored.
    site_host="${SITE_HOST:-}"
    if printf '%s' "$site_host" | grep -Eq '^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'; then
        # search engines keep only the site in production (SITE_INDEXED, set by deploy-vm.sh), never a copy of it
        site_robots='add_header X-Robots-Tag "noindex, nofollow" always;'
        if [ "${SITE_INDEXED:-}" = "true" ]; then
            site_robots=''
        fi
        cat > "$site_config" <<EOF
server {
    listen 443 ssl;
    http2 on;
    server_name $site_host;

    ssl_certificate $certificate;
    ssl_certificate_key $private_key;
    ssl_protocols TLSv1.2 TLSv1.3;

    add_header Strict-Transport-Security "max-age=31536000" always;
    $site_robots

    # looked up on each request: nginx starts, and the platform works, while the site container is down
    resolver 127.0.0.11 valid=30s ipv6=off;
    set \$site_upstream http://site:80;

    # what the site sends to the platform (the quotes and the orders, RAFA-0004) and the notices of Asaas: the API answers it as the base domain, the operation's
    location /api/site/ {
        proxy_pass http://sipat_online_api;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header Connection "";
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
        client_max_body_size 64k;
    }

    location / {
        proxy_pass \$site_upstream;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header Connection "";
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
    }
}

# www is the site too: without this it falls on the companies' portal, where nobody has that address. The wildcard
# certificate covers it; one issued by HTTP-01 has only the hosts in use
server {
    listen 443 ssl;
    http2 on;
    server_name www.$site_host;

    ssl_certificate $certificate;
    ssl_certificate_key $private_key;
    ssl_protocols TLSv1.2 TLSv1.3;

    add_header Strict-Transport-Security "max-age=31536000" always;

    return 301 https://$site_host\$request_uri;
}
EOF
    fi
else
    cp /etc/nginx/sipat-online-http.conf /etc/nginx/conf.d/default.conf
fi

exec nginx -g 'daemon off;'
