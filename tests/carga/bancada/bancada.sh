#!/usr/bin/env bash
# Sobe e desce a plataforma da bancada: o compose da produção, com HTTPS, telemetria ligada e o banco de semear.sql.
# Só para uma máquina descartável (o GitHub Actions): escreve em /etc/letsencrypt e em /etc/hosts.
#
#   bancada.sh subir <pasta do código> <nome da versão>    usa as imagens sipat-api:<versão> e sipat-web:<versão>
#   bancada.sh descer <pasta do código> <nome da versão>
set -euo pipefail

acao="$1"; fonte="$(cd "$2" && pwd)"; versao="$3"
aqui="$(cd "$(dirname "$0")" && pwd)"
ambiente="$fonte/deploy/.env.bancada"

compor() { docker compose --project-name bancada --file "$fonte/deploy/compose.production.yaml" --env-file "$ambiente" "$@"; }

if [ "$acao" = descer ]; then compor --profile tools down --volumes --timeout 5; exit; fi

: "${SENHA:?a senha das contas da bancada}"
if ! grep -q bancada.test /etc/hosts; then
  echo '127.0.0.1 microsoft-demo.bancada.test ops.bancada.test bancada.test' | sudo tee -a /etc/hosts >/dev/null
  sudo mkdir -p /etc/letsencrypt/live/sipat-online /var/www/certbot
  sudo openssl req -x509 -newkey rsa:2048 -nodes -days 2 -subj /CN=bancada.test -addext 'subjectAltName=DNS:*.bancada.test' \
    -keyout /etc/letsencrypt/live/sipat-online/privkey.pem -out /etc/letsencrypt/live/sipat-online/fullchain.pem 2>/dev/null
fi

cat > "$ambiente" <<ENV
SIPAT_API_IMAGE=sipat-api:$versao
SIPAT_WEB_IMAGE=sipat-web:$versao
POSTGRES_PASSWORD=$SENHA
TENANT_ID=11111111-1111-1111-1111-111111111111
TENANT_KEY=microsoft-demo
TENANT_NAME=Microsoft
TENANT_BASE_DOMAIN=bancada.test
PLATFORM_HOST=ops.bancada.test
PLATFORM_OPERATOR_LOGIN_IDENTIFIER=operador
PLATFORM_OPERATOR_DISPLAY_NAME=Operador
PLATFORM_OPERATOR_PASSWORD=$SENHA
BOOTSTRAP_ADMIN_LOGIN_IDENTIFIER=admin
BOOTSTRAP_ADMIN_DISPLAY_NAME=Admin
BOOTSTRAP_ADMIN_PASSWORD=$SENHA
VIDEO_COPY_PATH=$fonte/deploy/copia
LOGIN_PER_ADDRESS_PER_MINUTE=100000
OTEL_EXPORTER_OTLP_ENDPOINT=http://aspire-dashboard:18889
OTEL_EXPORTER_OTLP_PROTOCOL=grpc
ENV

sql() { compor exec -T postgres psql -U sipat_online -d sipat_online -v ON_ERROR_STOP=1 -q "$@"; }

compor up --detach --wait postgres
sql -c "ALTER SYSTEM SET shared_preload_libraries = 'pg_stat_statements'"
compor restart --timeout 10 postgres
compor up --detach --wait postgres
sql -c 'CREATE EXTENSION IF NOT EXISTS pg_stat_statements'
# a demonstração só existe em desenvolvimento; a API que é medida sobe em produção
compor run --rm \
  -e ASPNETCORE_ENVIRONMENT=Development \
  -e SipatOnline__DemoPresentation__Enabled=true -e SipatOnline__DemoPresentation__VideoSizeBytes=1000000 \
  -e SipatOnline__Learning__DevelopmentSampleParticipant__LoginIdentifier=amostra \
  -e SipatOnline__Learning__DevelopmentSampleParticipant__DisplayName=Amostra \
  -e SipatOnline__Learning__DevelopmentSampleParticipant__Password="$SENHA" \
  db-init > "$aqui/db-init-$versao.log" 2>&1 || { tail -60 "$aqui/db-init-$versao.log"; exit 1; }
time sql < "$aqui/semear.sql"
compor up --detach --wait aspire-dashboard api web || { compor logs --tail 80 api web; exit 1; }
