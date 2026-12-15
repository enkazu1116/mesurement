#!/usr/bin/env bash
# Cloud Run サービスをカナリアで更新し、指標が悪ければ自動で旧リビジョンへ戻す。
#
# 使い方: canary-deploy.sh <service> <container> <image>
#
# 流れ:
#   1. 今 100% を受けているリビジョン（stable）を記録する
#   2. 新しいイメージでリビジョンを作る（--no-traffic、タグ canary）
#      → 起動プローブに失敗すればここで止まり、トラフィックは一切移らない
#   3. CANARY_STEPS の割合ごとにトラフィックを移し、CANARY_WAIT_SECONDS 待って canary_gate.py で判定
#      → 不合格なら stable へ 100% 戻して失敗終了（ログに CANARY_ROLLBACK を出す）
#   4. すべて合格なら --to-latest で 100% 昇格（Terraform の LATEST 指定と同じ状態に戻す）
#
# 必須の環境変数: PROJECT_ID REGION
# 任意の環境変数（既定値）:
#   CANARY_STEPS="10,50"          … 段階ごとの割合（%）
#   CANARY_WAIT_SECONDS=300       … 各段階で待つ秒数（Cloud Run の指標は 3 分ほど遅れて届く）
#   CANARY_MAX_5XX_RATIO=0.05     … 5xx の割合の上限
#   CANARY_MAX_P95_MS=0           … P95 の上限（0 なら判定しない。Blazor Server は WebSocket で意味がないので 0）
#   CANARY_MIN_REQUESTS=20        … 判定に必要な最小リクエスト数
#   CANARY_ON_LOW_TRAFFIC=promote … リクエストが足りないとき promote（次へ進む）か rollback か

set -euo pipefail

SERVICE="$1"
CONTAINER="$2"
IMAGE="$3"

: "${PROJECT_ID:?}" "${REGION:?}"
CANARY_STEPS="${CANARY_STEPS:-10,50}"
CANARY_WAIT_SECONDS="${CANARY_WAIT_SECONDS:-300}"
CANARY_MAX_5XX_RATIO="${CANARY_MAX_5XX_RATIO:-0.05}"
CANARY_MAX_P95_MS="${CANARY_MAX_P95_MS:-0}"
CANARY_MIN_REQUESTS="${CANARY_MIN_REQUESTS:-20}"
CANARY_ON_LOW_TRAFFIC="${CANARY_ON_LOW_TRAFFIC:-promote}"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
RUN_ARGS=(--project="${PROJECT_ID}" --region="${REGION}" --quiet)

log() { echo "[canary:${SERVICE}] $*"; }

describe() {
  gcloud run services describe "${SERVICE}" "${RUN_ARGS[@]}" --format=json
}

# --- 1. stable リビジョン -------------------------------------------------
STABLE_INFO="$(describe | python3 -c '
import json, sys
svc = json.load(sys.stdin)
targets = [t for t in svc.get("status", {}).get("traffic", []) if t.get("percent")]
top = max(targets, key=lambda t: t["percent"]) if targets else {}
print(top.get("revisionName", ""), top.get("percent", 0))
')"
read -r STABLE STABLE_PERCENT <<<"${STABLE_INFO}"

if [[ -z "${STABLE}" ]]; then
  log "serving revision not found; abort"
  exit 1
fi
if [[ "${STABLE_PERCENT}" != "100" ]]; then
  # 前回のカナリアが途中で止まった等。自動では判断せず人が確認する
  log "traffic is split (${STABLE} has ${STABLE_PERCENT}%). Fix traffic manually before deploying."
  exit 1
fi
log "stable revision: ${STABLE}"

# --- 2. トラフィックなしで新リビジョンを作成 ---------------------------------
CANARY_STARTED=0
CANARY=""

rollback() {
  local reason="$1"
  if [[ "${CANARY_STARTED}" == "1" ]]; then
    gcloud run services update-traffic "${SERVICE}" "${RUN_ARGS[@]}" \
      --to-revisions="${STABLE}=100" || true
  fi
  # 監視のログベースアラート（canary_rollback）がこの行を拾う
  echo "CANARY_ROLLBACK service=${SERVICE} canary=${CANARY:-none} stable=${STABLE} image=${IMAGE} reason=${reason}"
  exit 1
}

if ! gcloud run services update "${SERVICE}" "${RUN_ARGS[@]}" \
      --container="${CONTAINER}" \
      --image="${IMAGE}" \
      --no-traffic \
      --tag=canary; then
  rollback "revision_not_ready"
fi

CANARY="$(describe | python3 -c '
import json, sys
print(json.load(sys.stdin)["status"]["latestReadyRevisionName"])
')"
if [[ "${CANARY}" == "${STABLE}" ]]; then
  log "no new revision was created (same image?). nothing to do"
  exit 0
fi
log "canary revision: ${CANARY}"

# --- 3. 段階的にトラフィックを移して判定 -------------------------------------
IFS=',' read -r -a STEPS <<<"${CANARY_STEPS}"
for pct in "${STEPS[@]}"; do
  log "shift ${pct}% → ${CANARY}"
  gcloud run services update-traffic "${SERVICE}" "${RUN_ARGS[@]}" \
    --to-revisions="${CANARY}=${pct},${STABLE}=$((100 - pct))"
  CANARY_STARTED=1
  STEP_START="$(date -u +%Y-%m-%dT%H:%M:%SZ)"

  log "wait ${CANARY_WAIT_SECONDS}s"
  sleep "${CANARY_WAIT_SECONDS}"

  set +e
  ACCESS_TOKEN="$(gcloud auth print-access-token)" python3 "${SCRIPT_DIR}/canary_gate.py" \
    --project="${PROJECT_ID}" \
    --service="${SERVICE}" \
    --revision="${CANARY}" \
    --start="${STEP_START}" \
    --max-5xx-ratio="${CANARY_MAX_5XX_RATIO}" \
    --max-p95-ms="${CANARY_MAX_P95_MS}" \
    --min-requests="${CANARY_MIN_REQUESTS}"
  rc=$?
  set -e

  case "${rc}" in
    0) log "step ${pct}% passed" ;;
    20)
      if [[ "${CANARY_ON_LOW_TRAFFIC}" == "rollback" ]]; then
        rollback "low_traffic_at_${pct}pct"
      fi
      log "step ${pct}%: not enough requests to judge; continue (CANARY_ON_LOW_TRAFFIC=promote)"
      ;;
    10) rollback "metrics_failed_at_${pct}pct" ;;
    *) rollback "gate_error_at_${pct}pct" ;;
  esac
done

# --- 4. 昇格 ----------------------------------------------------------------
log "promote ${CANARY} to 100%"
gcloud run services update-traffic "${SERVICE}" "${RUN_ARGS[@]}" --to-latest
gcloud run services update-traffic "${SERVICE}" "${RUN_ARGS[@]}" --remove-tags=canary || true
echo "CANARY_PROMOTED service=${SERVICE} revision=${CANARY} image=${IMAGE}"
