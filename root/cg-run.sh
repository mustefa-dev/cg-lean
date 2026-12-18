#!/bin/bash
export PATH="/command:${PATH}"
E=/run/s6/container_environment
mkdir -p "$E"
while IFS= read -r -d '' pair; do
  name=${pair%%=*}
  case "$name" in ""|PWD|OLDPWD|SHLVL|_) continue ;; esac
  printf '%s' "${pair#*=}" > "$E/$name"
done < <(env -0)
D=/etc/s6-overlay/s6-rc.d
SKIP=" ci-service-check init-mods init-mods-package-install init-crontab-config "
finished=" "
pending=""
for s in "$D"/*/; do
  n=$(basename "$s")
  [ "$(cat "$s/type" 2>/dev/null)" = oneshot ] && pending="$pending $n"
done
while [ -n "${pending// /}" ]; do
  progress=0
  next=""
  for n in $pending; do
    ready=1
    for dep in $(ls "$D/$n/dependencies.d" 2>/dev/null); do
      [ -d "$D/$dep" ] || continue
      case "$finished" in *" $dep "*) ;; *) ready=0 ;; esac
    done
    if [ "$ready" = 1 ]; then
      case "$SKIP" in
        *" $n "*) ;;
        *) if [ -x "$D/$n/run" ]; then echo "[cg-run] $n"; "$D/$n/run"; fi ;;
      esac
      finished="$finished$n "
      progress=1
    else
      next="$next $n"
    fi
  done
  pending="$next"
  if [ "$progress" = 0 ]; then
    echo "[cg-run] cannot order:$pending"
    break
  fi
done
echo "[cg-run] starting selkies"
exec "$D/svc-selkies/run"
