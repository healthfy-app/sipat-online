#!/usr/bin/env bash
# Keeps the release that is running, right before a deploy writes the next one over it: its deploy folder (compose,
# nginx, settings) goes to releases/previous, and deploy-vm.sh leaves its images on the VM. rollback.sh goes back to
# it in seconds, with the very images that were running: nothing is built again.
#
# Which release is running is Docker's to say, not the settings file's: a deploy writes the file before it checks the
# signature, loads the images and changes the database, and one that stops there leaves in it a release that never ran.
#
# deploy-vm.sh sends it to the VM on every deploy. Usage: keep-release.sh <app path> <API image that is arriving>
set -euo pipefail

cd "$1"
arriving="$2"

if [ ! -f deploy/.env.production ]; then
  echo "Nothing runs here yet: no release to keep."
  exit 0
fi
written="$(grep '^SIPAT_API_IMAGE=' deploy/.env.production | cut -d= -f2- || true)"
# </dev/null: this script itself arrives on stdin
container="$(docker ps --quiet --filter "label=com.docker.compose.project=sipat-online-production" \
  --filter "label=com.docker.compose.service=api" --filter "label=com.docker.compose.oneoff=False" < /dev/null | head -n 1)"
running="$written"
if [ -n "$container" ]; then
  running="$(docker inspect --format '{{.Config.Image}}' "$container" < /dev/null)"
fi
if [ "$running" != "$written" ]; then
  # the last deploy stopped before the swap: the folder here is of a release that never ran, and the one it kept is the running one
  echo "The last deploy did not get to change the release ($running still runs): the kept release stays as it is."
  exit 0
fi
if [ -z "$running" ] || [ "$running" = "$arriving" ]; then
  # the same release again (a deploy run twice): what is kept stays the one before it
  echo "The release that arrives is the one running: the kept release stays as it is."
  exit 0
fi
sudo rm -rf releases/keeping
sudo mkdir -p releases/keeping
sudo cp -a deploy releases/keeping/deploy
sudo rm -rf releases/previous
sudo mv releases/keeping releases/previous
echo "Kept to go back to: $running"
