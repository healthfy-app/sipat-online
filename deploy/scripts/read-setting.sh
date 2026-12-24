# Sourced on the VM by the scripts that need a setting of deploy/.env.production, which deploy-vm.sh writes (not run on its own).
#
# read_setting <name>: its value without the quotes, or nothing when it is not there. SETTINGS_FILE says where the file is
# when the script does not run from the folder of the app.
read_setting() {
  local file="${SETTINGS_FILE:-deploy/.env.production}"
  [ -f "$file" ] || return 0
  sed -n "s/^$1=//p" "$file" | tail -n 1 | tr -d '"'"'"'\r'
}
