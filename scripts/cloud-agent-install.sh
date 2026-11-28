#!/usr/bin/env bash
# Cloud Agent install: deploy tooling for IaC + container builds.
# Idempotent. Runs from /agent; cds into the repo when present.
set -euo pipefail

# Enter the workspace repo if present (name may vary).
for _repo in /agent/repos/*; do
  if [[ -d "$_repo/iac/cloudrun" ]]; then
    cd "$_repo" || exit $?
    break
  fi
done

export DEBIAN_FRONTEND=noninteractive

need_cmd() { command -v "$1" >/dev/null 2>&1; }

sudo mkdir -p /usr/local/bin /usr/share/keyrings /etc/apt/keyrings /etc/docker

# --- Terraform ---
if ! need_cmd terraform; then
  TF_VER=1.9.8
  curl -fsSL "https://releases.hashicorp.com/terraform/${TF_VER}/terraform_${TF_VER}_linux_amd64.zip" -o /tmp/terraform.zip
  sudo apt-get update -qq
  sudo apt-get install -y -qq unzip >/dev/null
  sudo unzip -o /tmp/terraform.zip -d /usr/local/bin
  rm -f /tmp/terraform.zip /usr/local/bin/LICENSE.txt
fi

# --- Google Cloud SDK ---
if ! need_cmd gcloud; then
  curl -fsSL https://packages.cloud.google.com/apt/doc/apt-key.gpg \
    | sudo gpg --batch --yes --dearmor -o /usr/share/keyrings/cloud.google.gpg
  echo "deb [signed-by=/usr/share/keyrings/cloud.google.gpg] https://packages.cloud.google.com/apt cloud-sdk main" \
    | sudo tee /etc/apt/sources.list.d/google-cloud-sdk.list >/dev/null
  sudo apt-get update -qq
  sudo apt-get install -y -qq google-cloud-cli
fi

# --- Docker Engine (nested: fuse-overlayfs) ---
if ! need_cmd docker; then
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg \
    | sudo gpg --batch --yes --dearmor -o /etc/apt/keyrings/docker.gpg
  sudo chmod a+r /etc/apt/keyrings/docker.gpg
  # shellcheck disable=SC1091
  . /etc/os-release
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.gpg] https://download.docker.com/linux/ubuntu ${VERSION_CODENAME} stable" \
    | sudo tee /etc/apt/sources.list.d/docker.list >/dev/null
  sudo apt-get update -qq
  sudo apt-get install -y -qq \
    -o Dpkg::Options::="--force-confdef" \
    -o Dpkg::Options::="--force-confold" \
    docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin fuse-overlayfs
  sudo usermod -aG docker "$(id -un)" || true
fi

# Docker daemon config for nested Cloud Agent VMs
if [[ ! -f /etc/docker/daemon.json ]]; then
  printf '%s\n' '{' '  "storage-driver": "fuse-overlayfs",' '  "iptables": false,' '  "ip6tables": false' '}' \
    | sudo tee /etc/docker/daemon.json >/dev/null
fi

# Restore GCP credentials from Cloud Agent secret when present
if [[ -n "${GOOGLE_CREDENTIALS:-}" ]]; then
  mkdir -p "$HOME/.config/gcloud"
  printf '%s' "$GOOGLE_CREDENTIALS" > "$HOME/.config/gcloud/sa-key.json"
  chmod 600 "$HOME/.config/gcloud/sa-key.json"
  export GOOGLE_APPLICATION_CREDENTIALS="$HOME/.config/gcloud/sa-key.json"
  grep -q 'GOOGLE_APPLICATION_CREDENTIALS' "$HOME/.profile" 2>/dev/null \
    || echo 'export GOOGLE_APPLICATION_CREDENTIALS="$HOME/.config/gcloud/sa-key.json"' >> "$HOME/.profile"
  gcloud auth activate-service-account --key-file="$GOOGLE_APPLICATION_CREDENTIALS" >/dev/null
  if [[ -n "${TF_VAR_project_id:-}" ]]; then
    gcloud config set project "$TF_VAR_project_id" >/dev/null
  fi
fi

# Restore NuGet / .NET restore for API (dotnet is on the base image)
if [[ -f MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI/MeasurementSystemAPI.csproj ]]; then
  dotnet restore MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI/MeasurementSystemAPI.csproj -v q
fi

# Terraform providers for cloudrun stack (offline-friendly after first fetch)
if [[ -d iac/cloudrun ]]; then
  (cd iac/cloudrun && terraform init -backend=false -input=false >/dev/null)
fi

echo "cloud-agent-install: terraform=$(terraform version -json | jq -r .terraform_version) gcloud=$(gcloud version --format='value(Google Cloud SDK)' 2>/dev/null || echo ok) docker=$(docker --version | awk '{print $3}') dotnet=$(dotnet --version)"
