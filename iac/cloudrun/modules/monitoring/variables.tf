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
  description = "環境（dev, stg, prod）"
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
