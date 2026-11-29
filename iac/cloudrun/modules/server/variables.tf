variable "name" {
  type        = string
  description = "Cloud Run サービス名"
}

variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "region" {
  type        = string
  description = "Cloud Run をデプロイするリージョン"
}

variable "image" {
  type        = string
  description = "コンテナイメージ URL（Artifact Registry 等）"
}

variable "service_account_email" {
  type        = string
  description = "ランタイムサービスアカウントの email（ルート側で作成・IAM 付与済み想定）"
}

variable "container_port" {
  type        = number
  default     = 8080
  description = "コンテナが待ち受けるポート"
}

variable "cpu" {
  type        = string
  default     = "1"
  description = "CPU 上限"
}

variable "memory" {
  type        = string
  default     = "512Mi"
  description = "メモリ上限"
}

variable "allow_unauthenticated" {
  type        = bool
  default     = false
  description = "未認証（allUsers）からの呼び出しを許可するか"
}

variable "env_vars" {
  type        = map(string)
  default     = {}
  description = "追加の環境変数（GOOGLE_CLOUD_PROJECT は自動で付与）"
}

variable "secret_env_vars" {
  type = map(object({
    secret  = string
    version = optional(string, "latest")
  }))
  default     = {}
  description = "Secret Manager から注入する環境変数（env 名 → secret_id）"
}

variable "cloud_sql_instances" {
  type        = list(string)
  default     = []
  description = "Cloud SQL Auth Proxy で接続するインスタンス connection_name のリスト"
}

variable "vpc_network" {
  type        = string
  default     = ""
  description = "Direct VPC egress 用 VPC 名（空なら VPC 未接続）"
}

variable "vpc_subnetwork" {
  type        = string
  default     = ""
  description = "Direct VPC egress 用サブネット名（空なら VPC 未接続）"
}

variable "vpc_egress" {
  type        = string
  default     = "PRIVATE_RANGES_ONLY"
  description = "VPC egress（PRIVATE_RANGES_ONLY または ALL_TRAFFIC）"
}

variable "enable_otel_sidecar" {
  type        = bool
  default     = true
  description = "Google-Built OTel Collector サイドカーを API コンテナと同居させるか"
}

variable "collector_cpu" {
  type        = string
  default     = "1"
  description = "OTel Collector サイドカーの CPU 上限"
}

variable "collector_memory" {
  type        = string
  default     = "512Mi"
  description = "OTel Collector サイドカーのメモリ上限"
}
