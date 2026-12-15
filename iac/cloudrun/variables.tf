variable "project_id" {
  type        = string
  description = "Mesurement System Project ID"
}

variable "region" {
  type        = string
  default     = "asia-northeast1"
  description = "Google Cloudで使用するリージョン"
}

variable "deploy_cloud_run" {
  type        = bool
  default     = false
  description = "Mesurement System APIはArtifact Registryにデプロイ後に作成"
}

variable "deploy_cloud_run_web" {
  type        = bool
  default     = false
  description = "Blazor Server は Artifact Registry にイメージ push 後に作成（必ず deploy_cloud_run=true と併用）"
}

variable "web_cpu" {
  type        = string
  default     = "2"
  description = "Blazor Cloud Run の CPU 上限"
}

variable "web_memory" {
  type        = string
  default     = "2Gi"
  description = "Blazor Cloud Run のメモリ上限"
}

variable "web_timeout" {
  type        = string
  default     = "3600s"
  description = "Blazor Cloud Run のリクエストタイムアウト（SignalR 向け）"
}

variable "web_concurrency" {
  type        = number
  default     = 80
  description = "Blazor インスタンスあたりの最大同時リクエスト数"
}

variable "web_min_instances" {
  type        = number
  default     = 0
  description = "Blazor 最小インスタンス（本番は 1 推奨）"
}

variable "web_max_instances" {
  type        = number
  default     = 10
  description = "Blazor 最大インスタンス数"
}

variable "environment" {
  type        = string
  default     = "dev"
  description = "ステージ（dev | prod）。リソース名プレフィックスと state prefix に使う"
  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "環境はdevまたはprodを指定してください。"
  }
}

variable "manage_default_log_bucket" {
  type        = bool
  default     = false
  description = "プロジェクト共通の _Default ログバケット保持日数をこのステージが管理するか（同一プロジェクトでは1ステージのみ true）"
}

variable "manage_project_audit_config" {
  type        = bool
  default     = false
  description = "Cloud Run 監査ログ設定をこのステージが管理するか（同一プロジェクトでは1ステージのみ true）"
}

variable "network_subnet_cidr" {
  type        = string
  default     = ""
  description = "Cloud Run Direct VPC 用サブネット CIDR。空なら environment 既定（dev=10.10.0.0/24, prod=10.20.0.0/24）"
}

variable "db_instance_name" {
  type        = string
  default     = ""
  description = "Cloud SQL インスタンス名。空なら ms-<env>-db"
}

variable "db_tier" {
  type        = string
  default     = "db-f1-micro"
  description = "Cloud SQL マシンタイプ"
}

variable "db_deletion_protection" {
  type        = bool
  default     = false
  description = "Cloud SQL 削除保護（prod は true 推奨）"
}

variable "db_backup_enabled" {
  type        = bool
  default     = false
  description = "Cloud SQL バックアップ有効化（prod は true 推奨）"
}

variable "alert_email" {
  type        = string
  description = "Monitoring アラート通知先メールアドレス"
}

variable "log_retention_days" {
  type        = number
  default     = 30
  description = "Cloud Logging _Default バケットの保持日数"
}

variable "alert_latency_p95_ms" {
  type        = number
  default     = 2000
  description = "リクエストレイテンシ P95 のアラート閾値（ミリ秒）"
}

variable "alert_5xx_count" {
  type        = number
  default     = 5
  description = "5分間あたりの 5xx レスポンス数アラート閾値"
}

variable "alert_startup_latency_ms" {
  type        = number
  default     = 10000
  description = "コンテナ起動レイテンシ P95 のアラート閾値（ミリ秒）"
}

variable "enable_uptime_check" {
  type        = bool
  default     = false
  description = "API /health の外形監視（Uptime check）を作るか"
}

variable "enable_slo" {
  type        = bool
  default     = false
  description = "API 可用性 SLO とエラーバジェット消費アラートを作るか（低トラフィックの dev では誤報が多い）"
}

variable "slo_availability_goal" {
  type        = number
  default     = 0.995
  description = "API 可用性 SLO の目標（5xx 以外の割合）"
}

variable "billing_account_id" {
  type        = string
  default     = ""
  description = "予算アラート用 Billing Account ID（XXXXXX-XXXXXX-XXXXXX）。空なら予算を作らない"
}

variable "monthly_budget_amount" {
  type        = number
  default     = 15000
  description = "月次予算額（budget_currency の単位。既定は 15000 JPY）"
}

variable "budget_currency" {
  type        = string
  default     = "JPY"
  description = "予算の通貨コード"
}

variable "enable_identity_platform" {
  type        = bool
  default     = true
  description = "Identity Platform（Email/Password 等）を有効化"
}

variable "enable_iap_blazor" {
  type        = bool
  default     = false
  description = "Blazor 前面に HTTPS LB + IAP を作成（domain と OAuth client が必要）"
}

variable "enable_cloud_armor" {
  type        = bool
  default     = true
  description = "IAP LB の Backend Service に Cloud Armor WAF を付与（enable_iap_blazor 時のみ有効）"
}

variable "cloud_armor_waf_preview" {
  type        = bool
  default     = false
  description = "Cloud Armor WAF を preview（ログのみ）で動かすか。dev 導入時 true 推奨"
}

variable "cloud_armor_waf_sensitivity" {
  type        = number
  default     = 1
  description = "OWASP WAF sensitivity（1〜4）"
}

variable "cloud_armor_rate_limit_rpm" {
  type        = number
  default     = 500
  description = "1 IP あたり 60 秒間のリクエスト上限"
}

variable "cloud_armor_adaptive_protection" {
  type        = bool
  default     = false
  description = "Adaptive Protection（L7 DDoS）。Plus 契約が必要な場合あり"
}

variable "blazor_domain" {
  type        = string
  default     = ""
  description = "Blazor IAP LB のドメイン（例: app.example.com）"
}

variable "iap_oauth_client_id" {
  type        = string
  default     = ""
  description = "IAP 用 OAuth 2.0 client ID"
}

variable "iap_oauth_client_secret" {
  type        = string
  default     = ""
  sensitive   = true
  description = "IAP 用 OAuth 2.0 client secret"
}

variable "iap_accessor_member" {
  type        = string
  default     = "allAuthenticatedUsers"
  description = "IAP httpsResourceAccessor の member（本番は Google グループ推奨）"
}

variable "gcip_login_page_uri" {
  type        = string
  default     = ""
  description = "IAP 外部 ID 用サインイン URL（apiKey クエリ必須。例: https://site.web.app/?apiKey=...）。空なら未設定"
}

variable "enable_firebase_authui" {
  type        = bool
  default     = false
  description = "公開ログイン用 Firebase Hosting サイトを作成する"
}

variable "firebase_authui_site_id" {
  type        = string
  default     = "mesurement-system-authui"
  description = "Firebase Hosting site ID（公開ログイン）"
}

variable "firebase_authui_custom_domain" {
  type        = string
  default     = ""
  description = "公開ログイン独自ドメイン（例: auth.mesurement-system.enkazu97.uk）"
}

variable "identity_authorized_domains_extra" {
  type        = list(string)
  default     = []
  description = "Identity Platform authorized domains の追加分"
}

variable "gcip_tenant_ids" {
  type        = list(string)
  default     = ["_"]
  description = "GCIP tenant IDs（プロジェクト既定は [\"_<PROJECT_NUMBER>\"] が多い）"
}

variable "enable_google_idp" {
  type        = bool
  default     = false
  description = "Identity Platform で Google IdP を有効化"
}

variable "google_idp_client_id" {
  type        = string
  default     = ""
  description = "Google IdP client ID"
}

variable "google_idp_client_secret" {
  type        = string
  default     = ""
  sensitive   = true
  description = "Google IdP client secret"
}

variable "saml_providers" {
  type = list(object({
    name             = string
    display_name     = string
    idp_entity_id    = string
    sso_url          = string
    sp_entity_id     = string
    callback_uri     = string
    idp_certificates = list(string)
    sign_request     = optional(bool, true)
  }))
  default     = []
  description = "Identity Platform に追加する SAML IdP"
}

variable "oidc_providers" {
  type = list(object({
    name          = string
    display_name  = string
    client_id     = string
    client_secret = string
    issuer        = string
  }))
  default     = []
  description = "Identity Platform に追加する OIDC IdP"
}

variable "iap_jwt_audience_override" {
  type        = string
  default     = ""
  description = "API IapJwt__Audience の上書き（空なら IAP LB の aud を使用）"
}
