#!/usr/bin/env bash
# Keeps on this VM a copy of the videos of the R2 bucket, for contingency.
#
# The participants watch straight from R2. A network that does not reach R2 gets the same file through the
# API (?via=server), and the API hands it over from this copy when the file is here: no trip to R2, and it
# still works with R2 itself out. A video the copy does not have yet is fetched from R2, as before.
#
# The bucket stays the one place where the videos live: this folder is only ever a copy of it, never the other
# way round, and it can be thrown away and filled again at any time. With VIDEO_COPY=true the API itself puts
# each version here the moment it finishes converting it; this script is what fills the folder the first time
# and what puts right, every night, whatever is missing or left over.
#
# What it does:
#   1. measures the bucket and the disk, and refuses to start if the copy would leave the disk with less
#      than VIDEO_COPY_MIN_FREE_GB free (the database lives on the same disk);
#   2. downloads what is new or changed to a folder aside, and only gives each file its place when it has
#      arrived whole (one rename on the same disk), so the API never reads half a file;
#   3. removes from here what is no longer in the bucket. The copy is the last resort if the bucket is ever
#      emptied by mistake, so a run that would remove a large part of it at once removes nothing and says so.
#
# Run from the systemd timer (deploy/systemd/sipat-video-copy.timer, every night) or by hand on the VM:
#   sudo deploy/scripts/copy-videos.sh            # copy
#   sudo deploy/scripts/copy-videos.sh --check    # only measure and say whether it fits
#
# Settings (environment variables, all optional; the R2 address, bucket and key come from deploy/.env.production):
#   VIDEO_COPY_PATH         where the copy is kept on the VM. Default: /var/lib/sipat-online/video-copy
#                           (the folder the api container reads; see deploy/compose.production.yaml)
#   VIDEO_COPY_MIN_FREE_GB  free space the disk keeps after the copy. Default: 10
#   VIDEO_COPY_BWLIMIT      rclone --bwlimit, for example 20M, to leave the network of the VM to the viewers.
#                           Default: no limit (the timer runs in the small hours)
#   VIDEO_COPY_ALLOW_PURGE  true: let this run remove more than a fifth of the copy (a large clean-up of the
#                           library that was really meant). Default: such a run removes nothing
#   RCLONE                  rclone command. Default: rclone. May hold a prefix (a `docker run ... rclone/rclone` line).
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

check_only=false
if [ "${1:-}" = "--check" ]; then
  check_only=true
fi

setting() {
  [ -f deploy/.env.production ] || return 0
  sed -n "s/^$1=//p" deploy/.env.production | tail -n 1 | tr -d '"'"'"'\r'
}

destination="${VIDEO_COPY_PATH:-$(setting VIDEO_COPY_PATH)}"
destination="${destination:-/var/lib/sipat-online/video-copy}"
min_free_gb="${VIDEO_COPY_MIN_FREE_GB:-$(setting VIDEO_COPY_MIN_FREE_GB)}"
min_free_gb="${min_free_gb:-10}"
RCLONE="${RCLONE:-rclone}"
# shellcheck disable=SC2206 # intentional word splitting of the command setting
rclone_cmd=($RCLONE)

if [ "$(setting VIDEO_STORAGE_PROVIDER)" != "R2" ]; then
  echo "The videos of this VM are not in R2 (VIDEO_STORAGE_PROVIDER): there is nothing to copy." >&2
  exit 1
fi
bucket="$(setting R2_VIDEO_BUCKET)"
endpoint="$(setting R2_SERVICE_URL)"
key_id="$(setting R2_ACCESS_KEY_ID)"
secret="$(setting R2_SECRET_ACCESS_KEY)"
if [ -z "$bucket" ] || [ -z "$endpoint" ] || [ -z "$key_id" ] || [ -z "$secret" ]; then
  echo "deploy/.env.production needs R2_SERVICE_URL, R2_VIDEO_BUCKET, R2_ACCESS_KEY_ID and R2_SECRET_ACCESS_KEY." >&2
  exit 1
fi
if ! [[ "$min_free_gb" =~ ^[0-9]+$ ]]; then
  echo "VIDEO_COPY_MIN_FREE_GB must be a whole number of gigabytes." >&2
  exit 1
fi
if ! [[ "$destination" =~ ^/[A-Za-z0-9._/-]+$ ]] || [ "$destination" = "/" ]; then
  echo "VIDEO_COPY_PATH must be an absolute path of its own (never the root of the disk)." >&2
  exit 1
fi

# the remote "sipatvideos" lives only in these variables: nothing is written to an rclone config file
export RCLONE_CONFIG_SIPATVIDEOS_TYPE=s3
export RCLONE_CONFIG_SIPATVIDEOS_PROVIDER=Cloudflare
export RCLONE_CONFIG_SIPATVIDEOS_ACCESS_KEY_ID="$key_id"
export RCLONE_CONFIG_SIPATVIDEOS_SECRET_ACCESS_KEY="$secret"
export RCLONE_CONFIG_SIPATVIDEOS_ENDPOINT="$endpoint"
# a key limited to one bucket cannot list or create buckets
export RCLONE_CONFIG_SIPATVIDEOS_NO_CHECK_BUCKET=true
unset key_id secret

# only the versions the players ask for (videos/<id>/480p.mp4, 720p.mp4, 1080p.mp4); the originals waiting for
# conversion (uploads/) are of no use here
source_path="sipatvideos:${bucket}/videos"
filters=(--include "/*/480p.mp4" --include "/*/720p.mp4" --include "/*/1080p.mp4")
live="$destination/videos"
incoming="$destination/.incoming"

mkdir -p "$live"
# readable by the api container, whoever it runs as; nothing here is written by it
chmod 755 "$destination" "$live"

# one copy at a time: the timer and a run by hand never work on the same files
exec 9> "$destination/.lock"
if ! flock --nonblock 9; then
  echo "Another copy is already running. Nothing was done."
  exit 0
fi

listing="$(mktemp)"
have="$(mktemp)"
gone_list="$(mktemp)"
trap 'rm -f "$listing" "$have" "$gone_list"' EXIT

echo "Measuring the bucket..."
measured="$("${rclone_cmd[@]}" size --json "${filters[@]}" "$source_path")"
bucket_bytes="$(printf '%s' "$measured" | sed -n 's/.*"bytes":[[:space:]]*\([0-9][0-9]*\).*/\1/p')"
bucket_files="$(printf '%s' "$measured" | sed -n 's/.*"count":[[:space:]]*\([0-9][0-9]*\).*/\1/p')"
if [ -z "$bucket_bytes" ] || [ -z "$bucket_files" ]; then
  echo "Could not measure the bucket: $measured" >&2
  exit 1
fi
copy_bytes="$(du -sb "$live" | cut -f1)"
free_bytes="$(df --output=avail -B1 "$destination" | tail -n 1 | tr -d ' ')"
# what the copy still has to grow; a copy larger than the bucket (videos removed since) only shrinks
to_grow=$(( bucket_bytes > copy_bytes ? bucket_bytes - copy_bytes : 0 ))
free_after=$(( free_bytes - to_grow ))
gb() { awk -v bytes="$1" 'BEGIN { printf "%.1f GB", bytes / 1073741824 }'; }

echo "Bucket: $bucket_files files, $(gb "$bucket_bytes"). Copy here: $(gb "$copy_bytes"). Free on the disk: $(gb "$free_bytes")."
echo "After the copy the disk keeps about $(gb "$free_after") free (the least allowed is ${min_free_gb} GB)."
if [ "$free_after" -lt $(( min_free_gb * 1073741824 )) ]; then
  echo "The copy does not fit: it would leave the disk with less than ${min_free_gb} GB free. Nothing was copied." >&2
  echo "Give the VM a larger disk, or lower VIDEO_COPY_MIN_FREE_GB if that margin is really not needed." >&2
  exit 1
fi
if [ "$check_only" = "true" ]; then
  echo "It fits. Nothing was copied (--check)."
  exit 0
fi

limit=()
if [ -n "${VIDEO_COPY_BWLIMIT:-}" ]; then
  limit=(--bwlimit "$VIDEO_COPY_BWLIMIT")
fi

# what a run that was cut short left behind is of no use: every run starts its folder aside from nothing
rm -rf "$incoming"
mkdir -p "$incoming"

echo "Downloading what is new or changed..."
# --compare-dest: a file the copy already has is not downloaded again
# --size-only: "has" is the same size. A version converted again never comes out with the very same number of
# bytes, and the dates cannot be trusted here: a file the API put in the copy carries the time it was copied
"${rclone_cmd[@]}" copy "${filters[@]}" "${limit[@]}" \
  --compare-dest "$live" --size-only --transfers 4 --checkers 8 \
  --stats 60s --stats-one-line --stats-log-level NOTICE \
  "$source_path" "$incoming"

# each file arrived whole: it takes its place in one step, so a reader finds either the old file or the new one
arrived=0
while IFS= read -r -d '' file; do
  relative="${file#"$incoming"/}"
  mkdir -p "$live/$(dirname "$relative")"
  chmod 644 "$file"
  mv -f "$file" "$live/$relative"
  arrived=$(( arrived + 1 ))
done < <(find "$incoming" -type f -name '*.mp4' -print0)
rm -rf "$incoming"
# what the API left half written when it was stopped in the middle of a copy (it writes under this name first)
find "$live" -type f -name '.*.partial' -mmin +60 -delete

# What is no longer in the bucket leaves the copy, with two cautions. A listing that comes back empty while the
# bucket was just measured with files is a listing that failed. And a run that would take away more than a fifth
# of the copy (and more than a handful of files) is more likely a bucket emptied by mistake than a clean-up: the
# copy may be all that is left of those videos, so it is kept until somebody says the removal was meant.
"${rclone_cmd[@]}" lsf --recursive --files-only "${filters[@]}" "$source_path" | sort > "$listing"
removed=0
(cd "$live" && find . -type f -name '*.mp4' | sed 's#^\./##' | sort) > "$have"
comm -13 "$listing" "$have" > "$gone_list"
gone_count="$(wc -l < "$gone_list")"
have_count="$(wc -l < "$have")"
if [ ! -s "$listing" ] && [ "$bucket_files" -ne 0 ]; then
  echo "The listing of the bucket came back empty: nothing was removed from the copy." >&2
elif [ "$gone_count" -gt 5 ] && [ $(( gone_count * 5 )) -gt "$have_count" ] && [ "${VIDEO_COPY_ALLOW_PURGE:-}" != "true" ]; then
  echo "$gone_count of the $have_count files of the copy are no longer in the bucket: too many to remove on their own. Nothing was removed." >&2
  echo "If the videos were really deleted, run once with VIDEO_COPY_ALLOW_PURGE=true. If not, the copy in $live is what is left of them." >&2
else
  while IFS= read -r gone; do
    rm -f "$live/$gone"
    removed=$(( removed + 1 ))
  done < "$gone_list"
  find "$live" -mindepth 1 -type d -empty -delete
fi

chmod -R a+rX "$live"

echo "Copy done: $arrived arrived, $removed removed. Now $(find "$live" -type f -name '*.mp4' | wc -l) files, $(gb "$(du -sb "$live" | cut -f1)") in $destination."
