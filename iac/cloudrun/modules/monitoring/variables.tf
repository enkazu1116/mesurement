variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "service_name" {
  type        = string
  description = "監視対象の Cloud Run サービス名"
}

variable "environment" {
  type        = string
  description = "ステージ（dev | prod）"
}

variable "alert_email" {
  type        = string
  description = "Monitoring アラート通知先メールアドレス"
}

variable "alert_latency_p95_ms" {
  type        = number
  description = "リクエストレイテンシ P95 のアラート閾値（ミリ秒）"
}

variable "alert_5xx_count" {
  type        = number
  description = "5分間あたりの 5xx レスポンス数アラート閾値"
}

variable "alert_startup_latency_ms" {
  type        = number
  description = "コンテナ起動レイテンシ P95 のアラート閾値（ミリ秒）"
}

variable "billing_account_id" {
  type        = string
  description = "予算アラート用 Billing Account ID（XXXXXX-XXXXXX-XXXXXX）。空なら予算を作らない"
  default     = ""
}

variable "monthly_budget_amount" {
  type        = number
  description = "月次予算額（budget_currency の単位。JPY なら円）"
  default     = 15000
}

variable "budget_currency" {
  type        = string
  description = "予算の通貨コード"
  default     = "JPY"
}

variable "region" {
  type        = string
  description = "Cloud Run のリージョン（外形監視の invoker 付与に使う）"
}

variable "app_service_name" {
  type        = string
  default     = ""
  description = "監視対象の Blazor Cloud Run サービス名。空なら Blazor の監視を作らない"
}

variable "migrate_job_name" {
  type        = string
  default     = ""
  description = "スキーマ移行の Cloud Run Job 名。空なら失敗アラートを作らない"
}

variable "api_service_url" {
  type        = string
  default     = ""
  description = "API の Cloud Run URL（https://...run.app）。空なら外形監視を作らない"
}

variable "enable_uptime_check" {
  type        = bool
  default     = false
  description = "API /health の外形監視（Uptime check）を作るか。チェックのたびに API と DB が起動する点に注意"
}

variable "uptime_check_period" {
  type        = string
  default     = "300s"
  description = "外形監視の間隔（60s / 300s / 600s / 900s）"
}

variable "enable_slo" {
  type        = bool
  default     = false
  description = "API 可用性 SLO とエラーバジェット消費アラートを作るか（低トラフィック環境では誤報が多い）"
}

variable "slo_availability_goal" {
  type        = number
  default     = 0.995
  description = "API 可用性 SLO の目標（5xx 以外の割合）"
}
