#!/usr/bin/env bash
# banco.sh <rótulo>: quantas linhas cada tabela tem, e as migrações; "depois" compara com "antes" (nada pode sumir)
set -euo pipefail
sql() { docker exec -i sipat-online-production-postgres-1 psql -U sipat_online -d sipat_online -At -F ' ' "$@"; }
sql <<'SQL' > "/tmp/tabelas-$1.txt"
select table_schema || '.' || table_name, (xpath('/row/c/text()', query_to_xml(format('select count(*) as c from %I.%I', table_schema, table_name), false, true, '')))[1]::text
from information_schema.tables where table_type = 'BASE TABLE' and table_schema not in ('pg_catalog', 'information_schema') order by 1
SQL
echo "$1: $(wc -l < "/tmp/tabelas-$1.txt") tabelas, $(awk '{ s += $2 } END { print s }' "/tmp/tabelas-$1.txt") linhas"
if [ "$1" != antes ]; then diff "/tmp/tabelas-uso.txt" "/tmp/tabelas-$1.txt" || true; fi
sql -c "select * from public.\"__EFMigrationsHistory\" order by 1 desc limit 8" 2> /dev/null || sql -c "select table_schema from information_schema.tables where table_name = '__EFMigrationsHistory'"
