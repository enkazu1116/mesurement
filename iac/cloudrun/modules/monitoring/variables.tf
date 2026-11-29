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
