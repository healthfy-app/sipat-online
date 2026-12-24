#!/usr/bin/env bash
# uma versão cuja API nunca abre: a subida tem de falhar e a máquina voltar sozinha para a que estava no ar
set -euo pipefail
running() { docker inspect -f '{{.Config.Image}}' sipat-online-production-api-1 sipat-online-production-web-1 | tr '\n' ' '; }
good="$(running)"
git worktree add -q --detach /tmp/quebrada HEAD
sed -i '0,/^  api:$/s//  api:\n    entrypoint: ["sleep", "100000"]/' /tmp/quebrada/deploy/compose.production.yaml
grep -n -A1 '^  api:$' /tmp/quebrada/deploy/compose.production.yaml
git -C /tmp/quebrada -c user.name=ensaio -c user.email=ensaio@example.com commit -qam "versão que não abre"
if bash ensaio/sobe.sh /tmp/quebrada quebrada; then echo "A SUBIDA QUEBRADA PASSOU"; exit 1; fi
echo "no ar: $(running)"; [ "$(running)" = "$good" ]
. /tmp/ensaio.env; curl -fsS "https://$PLATFORM_HOST/health/ready"; echo
