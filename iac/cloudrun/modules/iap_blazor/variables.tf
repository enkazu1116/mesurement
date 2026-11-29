variable "project_id" {
  type        = string
  description = "GCP project ID"
}

variable "region" {
  type        = string
  description = "Cloud Run / NEG region"
}

variable "name_prefix" {
  type        = string
  description = "Resource name prefix"
}

variable "cloud_run_service_name" {
  type        = string
  description = "Blazor Cloud Run service name"
}

variable "domain" {
  type        = string
  description = "HTTPS 証明書用ドメイン（例: app.example.com）"
}

variable "iap_oauth_client_id" {
  type        = string
  description = "IAP 用 OAuth 2.0 client ID"
}

variable "iap_oauth_client_secret" {
  type        = string
  sensitive   = true
  description = "IAP 用 OAuth 2.0 client secret"
}

variable "iap_accessor_member" {
  type        = string
  default     = "allAuthenticatedUsers"
  description = "IAP アクセスを許可する IAM member（本番はグループ推奨）"
}

variable "gcip_login_page_uri" {
  type        = string
  default     = ""
  description = "Identity Platform サインインページ URL（空なら gcip_settings を設定しない）"
}

variable "gcip_tenant_ids" {
  type        = list(string)
  default     = ["_"]
  description = "GCIP tenant IDs（プロジェクトプロバイダは [\"_\"]）"
}

variable "enable_cloud_armor" {
  type        = bool
  default     = true
  description = "Blazor Backend Service に Cloud Armor（WAF）を付与するか"
}

variable "waf_preview_mode" {
  type        = bool
  default     = false
  description = "true なら WAF ルールはログのみ（遮断しない）。導入直後のチューニング用"
}

variable "waf_sensitivity" {
  type        = number
  default     = 1
  description = "OWASP preconfigured WAF の sensitivity（1=厳選、4=最大。高いほど誤検知増）"
  validation {
    condition     = var.waf_sensitivity >= 1 && var.waf_sensitivity <= 4
    error_message = "waf_sensitivity は 1〜4 です。"
  }
}

variable "rate_limit_requests_per_interval" {
  type        = number
  default     = 500
  description = "1 IP あたり rate limit のリクエスト数上限"
}

variable "rate_limit_interval_sec" {
  type        = number
  default     = 60
  description = "rate limit の集計秒数"
}

variable "enable_adaptive_protection" {
  type        = bool
  default     = false
  description = "Adaptive Protection（L7 DDoS）。Managed Protection Plus が必要な場合あり"
}

variable "cloud_armor_verbose_logging" {
  type        = bool
  default     = false
  description = "Cloud Armor の詳細ログ（VERBOSE）"
}
