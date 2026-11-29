#!/usr/bin/env bash
# ステージ（dev|prod）を指定して terraform を実行する。
# 用法:
#   ./scripts/tf-env.sh dev init
#   ./scripts/tf-env.sh dev plan
#   ./scripts/tf-env.sh prod apply
# .env がある場合は with-env.sh 経由で秘密変数を付与する。
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ENV_NAME="${1:-}"
shift || true

if [[ -z "$ENV_NAME" || ( "$ENV_NAME" != "dev" && "$ENV_NAME" != "prod" ) ]]; then
  echo "usage: $0 <dev|prod> <terraform-args...>" >&2
  echo "  e.g. $0 dev plan" >&2
  echo "       $0 prod apply" >&2
  exit 1
fi

if [[ $# -eq 0 ]]; then
  echo "usage: $0 $ENV_NAME <terraform-subcommand> [args...]" >&2
  exit 1
fi

cd "$ROOT"

BUCKET="${TFSTATE_BUCKET:-${PROJECT_ID:-}-tfstate}"
if [[ -z "${PROJECT_ID:-}" && -f "$ROOT/.env" ]]; then
  # shellcheck disable=SC1091
  set -a && source "$ROOT/.env" && set +a
  BUCKET="${TFSTATE_BUCKET:-${PROJECT_ID}-tfstate}"
fi

if [[ -z "${PROJECT_ID:-}" ]]; then
  echo "PROJECT_ID is required (export or set in .env)" >&2
  exit 1
fi

TFVARS="envs/${ENV_NAME}.tfvars"
BACKEND_HCL="backends/${ENV_NAME}.hcl"

run_tf() {
  if [[ -f "$ROOT/.env" ]]; then
    exec "$ROOT/scripts/with-env.sh" terraform "$@"
  fi
  exec terraform "$@"
}

cmd="$1"
shift || true

case "$cmd" in
  init)
    run_tf init \
      -backend-config="$BACKEND_HCL" \
      -backend-config="bucket=${BUCKET}" \
      "$@"
    ;;
  plan|apply|destroy|console|import|refresh)
    run_tf "$cmd" \
      -var="project_id=${PROJECT_ID}" \
      -var-file="$TFVARS" \
      "$@"
    ;;
  *)
    # fmt / validate など backend 不要なコマンド
    run_tf "$cmd" "$@"
    ;;
esac
