variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "region" {
  type        = string
  description = "Cloud SQL を配置するリージョン"
}

variable "instance_name" {
  type        = string
  default     = "measurement-system-db"
  description = "Cloud SQL インスタンス名"
}

variable "database_name" {
  type        = string
  default     = "measurement"
  description = "作成するデータベース名"
}

variable "tier" {
  type        = string
  default     = "db-f1-micro"
  description = "マシンタイプ（開発向け最小構成）"
}

variable "deletion_protection" {
  type        = bool
  default     = false
  description = "削除保護（開発は false 推奨）"
}

variable "backup_enabled" {
  type        = bool
  default     = false
  description = "自動バックアップを有効にするか（本番は true 推奨）"
}

variable "private_network_id" {
  type        = string
  description = "Cloud SQL Private IP 用 VPC ネットワーク ID（PSA 済み）"
}

variable "transaction_log_retention_days" {
  type        = number
  default     = 7
  description = "PITR 用 WAL の保持日数（1〜7、Enterprise Edition）"
}

variable "retained_backups" {
  type        = number
  default     = 7
  description = "保持する自動バックアップ世代数"
}

variable "iam_service_account_emails" {
  type        = map(string)
  default     = {}
  description = "IAM DB ユーザーとして登録する SA（キーは論理名: api / migrator など）"
}
