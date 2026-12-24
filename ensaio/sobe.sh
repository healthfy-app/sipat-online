#!/usr/bin/env bash
# sobe.sh <pasta do código> <rótulo>: o roteiro de subida daquela versão, medindo quanto tempo a plataforma ficou sem responder
set -euo pipefail
set -a; . /tmp/ensaio.env; set +a
health="https://$PLATFORM_HOST/health/ready"
rm -f /tmp/parar
( while [ ! -f /tmp/parar ]; do printf '%s %s\n' "$(date +%s.%N | cut -c1-14)" "$(curl -s -o /dev/null -m 2 -w '%{http_code}' "$health" || true)"; sleep 0.25; done > "/tmp/saida/pulso-$2.txt" ) &
cd "$1"
code=0
bash deploy/scripts/deploy-vm.sh > "/tmp/saida/subida-$2.log" 2>&1 || code=$?
touch /tmp/parar; wait
grep -E "^==>|SWAP|REMOTE-DONE|Kept|Going back|ROLLBACK|error|Error|ERROR|WARN|version|does not|did not|Public site|Healthy|Unhealthy" "/tmp/saida/subida-$2.log" | grep -vE "npm (warn|notice)" | cut -c1-220 | tail -60
awk '$2 == "200" { up = 1 } up { if ($2 != "200") { if (!from) from = $1; last = $1 } else if (from) { printf "sem resposta por %.1f s\n", $1 - from; from = 0 } }' "/tmp/saida/pulso-$2.txt"
[ "$code" = 0 ] || { echo "A SUBIDA FALHOU ($code)"; tail -40 "/tmp/saida/subida-$2.log" | cut -c1-300; }
exit "$code"
