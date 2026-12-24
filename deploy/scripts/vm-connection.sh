# Sourced by deploy-vm.sh, rollback-vm.sh and the workflows that talk to a VM (not run on its own).
#
# The one place that knows how to reach it. From the settings of the environment (DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH
# DEPLOY_SSH_KEY_FILE DEPLOY_KNOWN_HOSTS_FILE) it checks them and gives:
#   remote <command>          runs it on the VM over SSH
#   require_settings <name>…  ends the script when one of them is empty
#   platform_answers          the API's own answer at PLATFORM_HOST, with the database asked
#
# In GitHub Actions the key and the known hosts come as secrets (DEPLOY_SSH_PRIVATE_KEY, DEPLOY_SSH_KNOWN_HOSTS): they go
# to files of the runner, which the "Clean up" step of the workflow deletes.

require_settings() {
  local name
  for name in "$@"; do
    if [ -z "${!name:-}" ]; then
      echo "Missing setting: $name" >&2
      exit 1
    fi
  done
}

if [ -n "${DEPLOY_SSH_PRIVATE_KEY:-}" ]; then
  require_settings DEPLOY_SSH_KNOWN_HOSTS RUNNER_TEMP
  export DEPLOY_SSH_KEY_FILE="$RUNNER_TEMP/deploy_key"
  export DEPLOY_KNOWN_HOSTS_FILE="$RUNNER_TEMP/known_hosts"
  (umask 077 && printf '%s\n' "$DEPLOY_SSH_PRIVATE_KEY" > "$DEPLOY_SSH_KEY_FILE" \
    && printf '%s\n' "$DEPLOY_SSH_KNOWN_HOSTS" > "$DEPLOY_KNOWN_HOSTS_FILE")
  unset DEPLOY_SSH_PRIVATE_KEY
fi

# without a domain of our own the hosts follow the IP: a new VM only changes DEPLOY_HOST
if [ -z "${TENANT_BASE_DOMAIN:-}" ] && [ -z "${PLATFORM_HOST:-}" ] \
    && [[ "${DEPLOY_HOST:-}" =~ ^[0-9]{1,3}(\.[0-9]{1,3}){3}$ ]]; then
  TENANT_BASE_DOMAIN="${DEPLOY_HOST//./-}.sslip.io"
  PLATFORM_HOST="ops.$TENANT_BASE_DOMAIN"
  echo "Hosts from DEPLOY_HOST: $PLATFORM_HOST and <company>.$TENANT_BASE_DOMAIN"
fi

if [ -z "${DEPLOY_SSH_KEY_FILE:-}" ]; then
  echo "Missing setting: DEPLOY_SSH_KEY_FILE (in GitHub, the secret DEPLOY_SSH_PRIVATE_KEY of the environment)" >&2
  exit 1
fi
require_settings DEPLOY_HOST DEPLOY_USER DEPLOY_APP_PATH DEPLOY_KNOWN_HOSTS_FILE
# it goes inside the commands the VM runs: nothing in it may close a quote
if ! [[ "$DEPLOY_APP_PATH" =~ ^/[A-Za-z0-9._/-]+$ ]]; then
  echo "DEPLOY_APP_PATH must be an absolute path." >&2
  exit 1
fi

remote() {
  ssh -i "$DEPLOY_SSH_KEY_FILE" -o BatchMode=yes -o StrictHostKeyChecking=yes \
    -o UserKnownHostsFile="$DEPLOY_KNOWN_HOSTS_FILE" -o ServerAliveInterval=30 "$DEPLOY_USER@$DEPLOY_HOST" "$@"
}

# /health is the proxy's, and says healthy even with the API down
platform_answers() {
  curl --fail --silent --show-error --retry 12 --retry-delay 10 --retry-all-errors "https://$PLATFORM_HOST/health/ready"
}
