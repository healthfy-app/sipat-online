#!/usr/bin/env bash
# Sobe e desce a plataforma da bancada: o compose da produção, com HTTPS, telemetria ligada e o banco de semear.sql.
# Só para uma máquina descartável (o GitHub Actions): escreve em /etc/letsencrypt e em /etc/hosts.
#
#   bancada.sh preparar <commit> <nome da versão>          o código em ../<versão> e as imagens de imagens/*-<versão>.tar.zst
#   bancada.sh subir <pasta do código> <nome da versão>    usa as imagens sipat-api:<versão> e sipat-web:<versão>
#   bancada.sh descer <pasta do código> <nome da versão>
#
# SENHA: a de todas as pessoas, inventada pela máquina antes de começar.
set -euo pipefail

acao="$1"; versao="$3"
aqui="$(cd "$(dirname "$0")" && pwd)"

if [ "$acao" = preparar ]; then
  git worktree add --quiet --detach "../$versao" "$(git merge-base HEAD "$2")"
  for parte in api web; do
    zstd -dc "imagens/$parte-$versao.tar.zst" | docker load --quiet
    docker tag "sipat-$parte:bancada" "sipat-$parte:$versao"
    rm "imagens/$parte-$versao.tar.zst"
  done
  exit
fi

fonte="$(cd "$2" && pwd)"
ambiente="$fonte/deploy/.env.bancada"
arquivos=(--file "$fonte/deploy/compose.production.yaml" --file "$fonte/deploy/bancada.yaml")
# só no endereço da própria máquina: num GitHub Actions a porta 443 de outro endereço já tem dono. Com PERFIL, o .NET diz
# ao perf que função é cada pedaço do código compilado na hora, e o guarda onde o perf o reconhece
cat > "$fonte/deploy/bancada.yaml" <<YAML
services:
  web:
    ports: !override ["127.0.0.1:80:80", "127.0.0.1:443:443"]
  api:
    environment:
      DOTNET_PerfMapEnabled: "${PERFIL:-0}"
      DOTNET_EnableWriteXorExecute: "$((1 - ${PERFIL:-0}))"
YAML

compor() { docker compose --project-name bancada "${arquivos[@]}" --env-file "$ambiente" "$@"; }

if [ "$acao" = descer ]; then compor --profile tools down --volumes --timeout 5; exit; fi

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
# ao subir, a API desenha o PDF de cada certificado que ainda não foi guardado: numa produção que já roda isso está feito
for _ in $(seq 1 100); do
  faltam="$(sql -At -c 'SELECT count(*) FROM learning."ParticipationCertificates" WHERE "ArchiveKey" IS NULL')"
  if [ "$faltam" -eq 0 ]; then break; fi
  sleep 3
done
echo "certificados por guardar: $faltam"
# e os da semente, que ela confere ao subir, têm de continuar onde estavam: se mudam de lugar, está a redesenhar todos
sleep 8
redesenhados="$(sql -At -c "SELECT coalesce(sum(calls), 0) FROM pg_stat_statements WHERE query LIKE 'UPDATE learning.\"ParticipationCertificates\"%'")"
echo "certificados redesenhados: $redesenhados"
if [ "$redesenhados" -gt 100 ]; then echo 'a semente não acerta o lugar dos certificados (CertificateArchivePath.cs)' >&2; exit 1; fi
