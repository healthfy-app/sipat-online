#!/usr/bin/env bash
# Puts a VM back on the release it ran before the current one, in seconds (see rollback.sh, which it runs there).
# In GitHub: Actions -> Deploy production (or Deploy dev) -> Run workflow -> rollback.
#
# Settings (the same of deploy-vm.sh): DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_SSH_KEY_FILE
#           DEPLOY_KNOWN_HOSTS_FILE, and PLATFORM_HOST (empty = from the IP of DEPLOY_HOST, sslip.io)
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

if [ -z "${TENANT_BASE_DOMAIN:-}" ] && [ -z "${PLATFORM_HOST:-}" ] \
    && [[ "${DEPLOY_HOST:-}" =~ ^[0-9]{1,3}(\.[0-9]{1,3}){3}$ ]]; then
  PLATFORM_HOST="ops.${DEPLOY_HOST//./-}.sslip.io"
fi
for name in DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_SSH_KEY_FILE DEPLOY_KNOWN_HOSTS_FILE PLATFORM_HOST; do
  if [ -z "${!name:-}" ]; then
    echo "Missing setting: $name" >&2
    exit 1
  fi
done
if ! [[ "$DEPLOY_APP_PATH" =~ ^/[A-Za-z0-9._/-]+$ ]]; then
  echo "DEPLOY_APP_PATH must be an absolute path." >&2
  exit 1
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
echo "==> Go back to the previous release on $DEPLOY_HOST"
ssh -i "$DEPLOY_SSH_KEY_FILE" -o BatchMode=yes -o StrictHostKeyChecking=yes \
    -o UserKnownHostsFile="$DEPLOY_KNOWN_HOSTS_FILE" -o ServerAliveInterval=30 \
    "$DEPLOY_USER@$DEPLOY_HOST" "bash -s -- '$DEPLOY_APP_PATH'" < deploy/scripts/rollback.sh | tee "$work/remote.log"
if ! grep -q '^ROLLBACK-DONE$' "$work/remote.log"; then
  echo "The remote steps did not run to the end." >&2
  exit 1
fi

echo "==> Health check"
# as in deploy-vm.sh: the API's own answer, with the database asked
curl --fail --silent --show-error --retry 12 --retry-delay 10 --retry-all-errors "https://$PLATFORM_HOST/health/ready"
echo
echo "Operation portal: https://$PLATFORM_HOST"
if [ -n "${GITHUB_OUTPUT:-}" ]; then
  echo "url=https://$PLATFORM_HOST" >> "$GITHUB_OUTPUT"
fi
