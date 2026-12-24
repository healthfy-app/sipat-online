#!/usr/bin/env bash
set -euo pipefail
set -a; . /tmp/ensaio.env; set +a
exec node "ensaio/$1" "${@:2}"
