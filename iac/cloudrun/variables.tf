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
  description = "環境（dev, stg, prod）"
  validation {
    condition     = contains(["dev", "stg", "prod"], var.environment)
    error_message = "環境はdev, stg, prodのいずれかを指定してください。"
  }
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
