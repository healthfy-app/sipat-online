#!/usr/bin/env bash
# Goes back to the release that ran before the current one (kept by keep-release.sh): puts its deploy folder back
# and starts its images, which are still on the VM. Nothing is built and the database is not touched: the migrations
# only add, so the older code runs on the newer database. The release it leaves takes the kept place, so running it
# again undoes the going back.
#
# rollback-vm.sh sends it to the VM. Usage: rollback.sh <app path>
set -euo pipefail

cd "$1"
kept=releases/previous/deploy

if ! sudo test -f "$kept/.env.production"; then
  echo "This VM keeps no release to go back to (one is kept from the second deploy on)." >&2
  exit 1
fi
image_of() { sudo grep "^$1=" "$2" | cut -d= -f2-; }
for name in SIPAT_API_IMAGE SIPAT_WEB_IMAGE; do
  image="$(image_of "$name" "$kept/.env.production")"
  if [ -z "$image" ] || ! docker image inspect "$image" > /dev/null 2>&1; then
    echo "The image of the kept release is no longer on this VM ($name=$image): nothing was changed." >&2
    exit 1
  fi
done
leaving="$(image_of SIPAT_API_IMAGE deploy/.env.production)"
back="$(image_of SIPAT_API_IMAGE "$kept/.env.production")"
echo "Going back from $leaving to $back"

# before the folders change places: the release that comes back may be older than this script
bash deploy/scripts/keep-logs.sh "$1" < /dev/null || true

sudo rm -rf releases/leaving
sudo mv deploy releases/leaving
sudo mv "$kept" deploy
sudo mv releases/leaving "$kept"

compose=(docker compose --env-file deploy/.env.production --file deploy/compose.production.yaml)
# </dev/null: this script itself arrives on stdin; the time is for an API that keeps restarting (as in deploy-vm.sh)
timeout 300 "${compose[@]}" up -d --no-build --remove-orphans api web < /dev/null
if "${compose[@]}" config --services < /dev/null | grep -qx libras; then
  "${compose[@]}" up -d --no-build libras < /dev/null || echo "Libras did not start: the site goes on without its own avatar." >&2
fi
# the public site comes back with the release that had it; going back to one without it, --remove-orphans took it away
if "${compose[@]}" config --services < /dev/null | grep -qx site && sudo grep -q '^SITE_HOST=' deploy/.env.production; then
  "${compose[@]}" up -d --no-build site < /dev/null || echo "The public site did not start: the platform goes on without it." >&2
fi
"${compose[@]}" ps < /dev/null
echo "ROLLBACK-DONE"
