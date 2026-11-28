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
