#!/usr/bin/env bash
# a volta para a versão anterior (o botão "rollback" do GitHub usa este mesmo roteiro), com o banco já na nova; e o avanço de novo
set -euo pipefail
set -a; . /tmp/ensaio.env; set +a
running() { docker inspect -f '{{.Config.Image}}' sipat-online-production-api-1 sipat-online-production-web-1 sipat-online-production-site-1 | tr '\n' ' '; }
new="$(running)"; echo "nova: $new"
time bash deploy/scripts/rollback-vm.sh > /tmp/saida/volta.log 2>&1 || { tail -30 /tmp/saida/volta.log; exit 1; }
echo "voltou para: $(running)"; [ "$(running)" != "$new" ]
bash ensaio/roda.sh le.mjs voltou
bash ensaio/roda.sh compara.mjs antes voltou
bash deploy/scripts/rollback-vm.sh > /tmp/saida/avanco.log 2>&1 || { tail -30 /tmp/saida/avanco.log; exit 1; }
echo "avançou para: $(running)"; [ "$(running)" = "$new" ]
bash ensaio/roda.sh le.mjs avancou
bash ensaio/roda.sh compara.mjs depois avancou
