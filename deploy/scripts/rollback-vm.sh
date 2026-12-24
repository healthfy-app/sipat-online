#!/usr/bin/env bash
# Puts a VM back on the release it ran before the current one, in seconds (see rollback.sh, which it runs there).
# In GitHub: Actions -> Deploy production (or Deploy dev) -> Run workflow -> rollback.
#
# Settings (the same of deploy-vm.sh): DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_SSH_KEY_FILE
#           DEPLOY_KNOWN_HOSTS_FILE, and PLATFORM_HOST (empty = from the IP of DEPLOY_HOST, sslip.io)
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

# shellcheck source=deploy/scripts/vm-connection.sh
. deploy/scripts/vm-connection.sh
require_settings PLATFORM_HOST

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
echo "==> Go back to the previous release on $DEPLOY_HOST"
remote "bash -s -- '$DEPLOY_APP_PATH'" < deploy/scripts/rollback.sh | tee "$work/remote.log"
if ! grep -q '^ROLLBACK-DONE$' "$work/remote.log"; then
  echo "The remote steps did not run to the end." >&2
  exit 1
fi

echo "==> Health check"
platform_answers
echo
echo "Operation portal: https://$PLATFORM_HOST"
if [ -n "${GITHUB_OUTPUT:-}" ]; then
  echo "url=https://$PLATFORM_HOST" >> "$GITHUB_OUTPUT"
fi
