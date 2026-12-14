#!/usr/bin/env bash
# Keeps the logs of the containers a deploy is about to replace: Docker deletes a container's log with the container,
# so without this a trouble of the day before (a 502 of nginx, say) can no longer be looked into after a deploy.
# Run right before `docker compose up` (deploy-vm.sh, rollback.sh). It follows the logs in the background until the
# container goes away, so the last seconds, the ones of the swap, are kept too.
#
# Files: <app path>/logs/<UTC date>-<web|api>-<container>.log.gz, for the last 30 days. They have the addresses of the
# people: only the deploy user reads them. To read: zcat logs/20261214-092350-web-*.log.gz | grep '" 50'
#
# A trouble here never stops a deploy. Usage: keep-logs.sh <app path>
set -uo pipefail

days=30
# longer than a swap takes; a container that was not replaced stops being followed then
follow_seconds=300

umask 077
cd "$1" && mkdir -p logs || { echo "The logs of this release are not kept: no folder for them." >&2; exit 0; }
find logs -maxdepth 1 -type f -name '*.log.gz*' -mtime "+$days" -delete || true

stamp="$(date -u +%Y%m%d-%H%M%S)"
for service in web api; do
  container="$(docker ps --quiet --filter "label=com.docker.compose.project=sipat-online-production" \
    --filter "label=com.docker.compose.service=$service" --filter "label=com.docker.compose.oneoff=False" | head -n 1)"
  [ -n "$container" ] || continue
  file="logs/$stamp-$service-$container.log.gz"
  # every stream is let go of, or the SSH session of the deploy would wait for it
  (
    timeout "$follow_seconds" docker logs --follow --timestamps "$container" 2>&1 | gzip > "$file.part"
    mv "$file.part" "$file"
  ) < /dev/null > /dev/null 2>&1 &
  echo "Keeping the log of $service in $file"
done
exit 0
