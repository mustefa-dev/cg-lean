#!/bin/bash
if [ "$$" = 1 ]; then
  exec /init "$@"
fi
exec /cg-run.sh
