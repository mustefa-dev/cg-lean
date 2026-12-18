#!/bin/bash
set -uo pipefail
T0=$(date +%s%N)
log() { echo "cg-start: $(( ($(date +%s%N) - T0) / 1000000 ))ms $*"; }
if [ ! -e /.cg-ready ]; then
  if [ -z "${CG_RT_LINKS:-}" ]; then
    echo "cg-start: CG_RT_LINKS is missing"
    exit 1
  fi
  W=/var/tmp/cg
  mkdir -p "$W"
  curl -fsS --retry 5 -o "$W/links.txt" "$CG_RT_LINKS" || { echo "cg-start: links download failed"; exit 1; }
  : > "$W/curl.cfg"
  n=0
  while IFS= read -r url; do
    [ -n "$url" ] || continue
    printf 'url = "%s"\noutput = "%s/p%05d"\n' "$url" "$W" "$n" >> "$W/curl.cfg"
    n=$((n + 1))
  done < "$W/links.txt"
  log "pieces $n"
  curl -fsS --parallel --parallel-max "${CG_PARALLEL:-32}" --retry 5 --retry-all-errors -K "$W/curl.cfg" || { echo "cg-start: piece download failed"; exit 1; }
  log "downloaded $(du -sm "$W" | cut -f1) MB"
  cat "$W"/p[0-9]* | zstd -dc -T0 | tar -x -C / --numeric-owner -p --anchored --exclude=dev --exclude=proc --exclude=sys
  log "tar exit ${PIPESTATUS[2]}"
  rm -rf "$W"
  ldconfig
  touch /.cg-ready
  log "unpacked"
fi
if [ -n "${CG_HOOK_URL:-}" ]; then
  if curl -fsS --retry 3 -o /var/tmp/cg-hook.sh "$CG_HOOK_URL"; then
    log "hook start"
    bash /var/tmp/cg-hook.sh
    log "hook end"
  else
    echo "cg-start: hook download failed"
  fi
fi
exec /cg-entry.sh
