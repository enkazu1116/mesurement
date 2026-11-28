variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "name" {
  type        = string
  description = "GCS バケット名（グローバル一意）"
}

variable "location" {
  type        = string
  description = "バケットのロケーション"
}

variable "environment" {
  type        = string
  description = "環境ラベル（dev, stg, prod）"
}

variable "purpose" {
  type        = string
  description = "バケット用途ラベル（images / pdfs など）"
}

variable "runtime_service_account_email" {
  type        = string
  description = "オブジェクト読み書きを許可するランタイム SA の email"
}

variable "noncurrent_version_days" {
  type        = number
  default     = 90
  description = "非現行バージョンの保持日数"
}

variable "force_destroy" {
  type        = bool
  default     = false
  description = "バケット削除時にオブジェクトも削除するか（開発向け）"
}
