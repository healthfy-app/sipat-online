#!/usr/bin/env bash
# Em que a API gasta o processador, rota por rota: enche uma rota de chamadas e tira amostras com o perf, que enxerga o
# código da API, o do .NET e o do sistema. Depois de bancada.sh subir, com DOTNET_PerfMapEnabled=1 na API.
#
#   perfil.sh <pasta para os relatórios>
set -euo pipefail

saida="$1"; mkdir -p "$saida"
aqui="$(cd "$(dirname "$0")" && pwd)"
pid="$(docker inspect --format '{{.State.Pid}}' "$(docker compose --project-name bancada ps --quiet api)")"

for rota in inicio dia trecho chat sessao participacao; do
  # os primeiros segundos são do .NET ainda compilando a rota
  node "$aqui/encher.mjs" "$rota" 21 &
  sleep 12
  sudo perf record --quiet --freq 499 --call-graph fp --pid "$pid" --output perf.data -- sleep 7
  wait $!
  relatorio() { sudo perf report --force --input perf.data --stdio --call-graph none --percent-limit "$1" "${@:2}" 2>/dev/null | grep -v '^#' | grep -v '^$'; }
  {
    echo "== $rota: de quem é o tempo"; relatorio 0.5 --no-children --sort dso | sed -n 1,14p
    echo "== $rota: onde ele é gasto"; relatorio 0.4 --no-children --sort symbol | sed -n 1,45p
    echo "== $rota: por dentro de quê"; relatorio 1.5 --children --sort symbol | sed -n 1,160p
  } > "$saida/$rota.txt"
  sed -n '1,62p' "$saida/$rota.txt" | cut -c1-190
done
