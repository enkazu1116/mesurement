#!/usr/bin/env bash
# Cloud Agent start: ensure Docker daemon is up for image builds / deploys.
set -euo pipefail

# Enter the workspace repo if present (name may vary).
for _repo in /agent/repos/*; do
  if [[ -d "$_repo/iac/cloudrun" ]]; then
    cd "$_repo" || exit $?
    break
  fi
done

if [[ -n "${GOOGLE_CREDENTIALS:-}" ]]; then
  mkdir -p "$HOME/.config/gcloud"
  printf '%s' "$GOOGLE_CREDENTIALS" > "$HOME/.config/gcloud/sa-key.json"
  chmod 600 "$HOME/.config/gcloud/sa-key.json"
  export GOOGLE_APPLICATION_CREDENTIALS="$HOME/.config/gcloud/sa-key.json"
  if command -v gcloud >/dev/null 2>&1; then
    gcloud auth activate-service-account --key-file="$GOOGLE_APPLICATION_CREDENTIALS" --quiet >/dev/null 2>&1 || true
    if [[ -n "${TF_VAR_project_id:-}" ]]; then
      gcloud config set project "$TF_VAR_project_id" --quiet >/dev/null 2>&1 || true
    fi
  fi
fi

sudo mkdir -p /etc/docker /var/run
if [[ ! -f /etc/docker/daemon.json ]]; then
  printf '%s\n' '{' '  "storage-driver": "fuse-overlayfs",' '  "iptables": false,' '  "ip6tables": false' '}' \
    | sudo tee /etc/docker/daemon.json >/dev/null
fi

docker_ready() {
  docker info >/dev/null 2>&1 || sudo docker info >/dev/null 2>&1
}

if ! docker_ready; then
  # Clear stale pid/socket if previous dockerd died
  if [[ -f /var/run/docker.pid ]] && ! pgrep -x dockerd >/dev/null 2>&1; then
    sudo rm -f /var/run/docker.pid
    echo "Removed stale pid file."
  fi
  if [[ -S /var/run/docker.sock ]] && ! pgrep -x dockerd >/dev/null 2>&1; then
    sudo rm -f /var/run/docker.sock
  fi
  if ! pgrep -x dockerd >/dev/null 2>&1; then
    # nohup+disown: start scripts exit and would otherwise SIGHUP background dockerd
    sudo nohup dockerd >/tmp/dockerd.log 2>&1 </dev/null &
    disown || true
  fi
  for _ in $(seq 1 60); do
    if docker_ready; then
      break
    fi
    sleep 1
  done
fi

if [[ -S /var/run/docker.sock ]]; then
  sudo chmod 666 /var/run/docker.sock || true
fi

if docker_ready; then
  echo "measurement system deploy tooling ready (docker=up)"
else
  echo "measurement system deploy tooling ready (docker=down)" >&2
  tail -n 40 /tmp/dockerd.log 2>/dev/null || true
  # Do not fail the boot hard; agent can still run terraform/gcloud
fi
