#!/usr/bin/env bash
# o que os contêineres da versão nova registraram de erro até aqui
set -euo pipefail
for name in api web site libras; do docker logs "sipat-online-production-$name-1" > "/tmp/saida/registro-$name.log" 2>&1 || true; done
f=/tmp/saida/registro-api.log
echo "API: $(wc -l < $f) linhas"; head -3 $f | cut -c1-300
echo "falhas:"; grep -A2 -E '^(fail|crit):|"LogLevel":"(Error|Critical)"' $f | grep -v '^--' | sed -E 's/[0-9a-f-]{36}/…/g' | cut -c1-260 | sort | uniq -c | sort -rn | head -40 || true
echo "avisos:"; grep -A1 -E '^warn:|"LogLevel":"Warning"' $f | grep -v '^--' | sed -E 's/[0-9a-f-]{36}/…/g' | cut -c1-220 | sort | uniq -c | sort -rn | head -20 || true
echo "nginx:"; grep -E '\[(error|crit|alert|emerg|warn)\]' /tmp/saida/registro-web.log /tmp/saida/registro-site.log /tmp/saida/registro-libras.log | cut -c1-260 | sort | uniq -c | sort -rn | head -20 || true
echo "respostas 5xx no nginx:"; grep -oE '"(GET|POST|PUT|DELETE) [^"]+" 5[0-9][0-9]' /tmp/saida/registro-web.log | sort | uniq -c | sort -rn | head -20 || true
docker ps --format '{{.Names}} {{.Status}}'
