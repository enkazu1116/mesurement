#!/usr/bin/env bash
# .env を読み、terraform 実行時は -var で上書きする（-var-file より後勝ち）。
# 用法: ./scripts/with-env.sh terraform plan -var-file=envs/dev.tfvars
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ENV_FILE="${ENV_FILE:-$ROOT/.env}"

if [[ ! -f "$ENV_FILE" ]]; then
  echo "missing $ENV_FILE — copy .env.example to .env" >&2
  exit 1
fi

set -a
# shellcheck disable=SC1090
source "$ENV_FILE"
set +a

# TF_VAR_* は terraform 以外のツール用。terraform 本体は下で -var を付与する。
[[ -n "${PROJECT_ID:-}" ]] && export TF_VAR_project_id="$PROJECT_ID"
[[ -n "${ALERT_EMAIL:-}" ]] && export TF_VAR_alert_email="$ALERT_EMAIL"
[[ -n "${BLAZOR_DOMAIN:-}" ]] && export TF_VAR_blazor_domain="$BLAZOR_DOMAIN"
[[ -n "${ENABLE_IAP_BLAZOR:-}" ]] && export TF_VAR_enable_iap_blazor="$ENABLE_IAP_BLAZOR"
[[ -n "${IAP_OAUTH_CLIENT_ID:-}" ]] && export TF_VAR_iap_oauth_client_id="$IAP_OAUTH_CLIENT_ID"
[[ -n "${IAP_OAUTH_CLIENT_SECRET:-}" ]] && export TF_VAR_iap_oauth_client_secret="$IAP_OAUTH_CLIENT_SECRET"
[[ -n "${IAP_JWT_AUDIENCE_OVERRIDE:-}" ]] && export TF_VAR_iap_jwt_audience_override="$IAP_JWT_AUDIENCE_OVERRIDE"
[[ -n "${IAP_ACCESSOR_MEMBER:-}" ]] && export TF_VAR_iap_accessor_member="$IAP_ACCESSOR_MEMBER"
[[ -n "${GCIP_LOGIN_PAGE_URI:-}" ]] && export TF_VAR_gcip_login_page_uri="$GCIP_LOGIN_PAGE_URI"
# Google IdP は Web タイプ OAuth クライアント必須（IAP クライアント流用は redirect_uri_mismatch）
if [[ -n "${GOOGLE_IDP_CLIENT_ID:-}" && -n "${IAP_OAUTH_CLIENT_ID:-}" && "${GOOGLE_IDP_CLIENT_ID}" == "${IAP_OAUTH_CLIENT_ID}" ]]; then
  echo "warning: GOOGLE_IDP_CLIENT_ID が IAP_OAUTH_CLIENT_ID と同じです。Web タイプ OAuth クライアントに差し替えてください（__/auth/handler 用）。" >&2
fi
[[ -n "${GOOGLE_IDP_CLIENT_ID:-}" ]] && export TF_VAR_google_idp_client_id="$GOOGLE_IDP_CLIENT_ID"
[[ -n "${GOOGLE_IDP_CLIENT_SECRET:-}" ]] && export TF_VAR_google_idp_client_secret="$GOOGLE_IDP_CLIENT_SECRET"

if [[ $# -eq 0 ]]; then
  echo "usage: $0 <command> [args...]" >&2
  echo "  e.g. $0 terraform plan -var-file=envs/dev.tfvars" >&2
  exit 1
fi

cd "$ROOT"

# terraform plan/apply/console/import 等: CLI -var が -var-file より優先される
if [[ "$1" == "terraform" ]]; then
  extra_vars=()
  [[ -n "${PROJECT_ID:-}" ]] && extra_vars+=(-var "project_id=${PROJECT_ID}")
  [[ -n "${ALERT_EMAIL:-}" ]] && extra_vars+=(-var "alert_email=${ALERT_EMAIL}")
  [[ -n "${BLAZOR_DOMAIN:-}" ]] && extra_vars+=(-var "blazor_domain=${BLAZOR_DOMAIN}")
  [[ -n "${ENABLE_IAP_BLAZOR:-}" ]] && extra_vars+=(-var "enable_iap_blazor=${ENABLE_IAP_BLAZOR}")
  [[ -n "${IAP_OAUTH_CLIENT_ID:-}" ]] && extra_vars+=(-var "iap_oauth_client_id=${IAP_OAUTH_CLIENT_ID}")
  [[ -n "${IAP_OAUTH_CLIENT_SECRET:-}" ]] && extra_vars+=(-var "iap_oauth_client_secret=${IAP_OAUTH_CLIENT_SECRET}")
  [[ -n "${IAP_JWT_AUDIENCE_OVERRIDE:-}" ]] && extra_vars+=(-var "iap_jwt_audience_override=${IAP_JWT_AUDIENCE_OVERRIDE}")
  [[ -n "${IAP_ACCESSOR_MEMBER:-}" ]] && extra_vars+=(-var "iap_accessor_member=${IAP_ACCESSOR_MEMBER}")
  [[ -n "${GCIP_LOGIN_PAGE_URI:-}" ]] && extra_vars+=(-var "gcip_login_page_uri=${GCIP_LOGIN_PAGE_URI}")
  [[ -n "${GOOGLE_IDP_CLIENT_ID:-}" ]] && extra_vars+=(-var "google_idp_client_id=${GOOGLE_IDP_CLIENT_ID}")
  [[ -n "${GOOGLE_IDP_CLIENT_SECRET:-}" ]] && extra_vars+=(-var "google_idp_client_secret=${GOOGLE_IDP_CLIENT_SECRET}")

  # terraform apply "tfplan" のように保存済み plan だけのときは -var を付けない
  if [[ $# -ge 2 && ( "$2" == "plan" || "$2" == "apply" || "$2" == "destroy" || "$2" == "console" || "$2" == "import" || "$2" == "refresh" ) ]]; then
    # apply で plan ファイルのみ: terraform apply tfplan.out（引数が1つで - で始まらない）
    if [[ "$2" == "apply" && $# -eq 3 && "$3" != -* && "$3" != *.tfvars && "$3" != *.tfvars.json ]]; then
      exec "$@"
    fi
    exec "$1" "$2" "${@:3}" "${extra_vars[@]}"
  fi
fi

exec "$@"
