variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "region" {
  type        = string
  default     = "asia-northeast1"
  description = "Cloud Build トリガー等のリージョン"
}

variable "github_owner" {
  type        = string
  description = "GitHub オーナー（ユーザーまたは Organization）"
}

variable "github_repo" {
  type        = string
  description = "GitHub リポジトリ名"
}

variable "repository_connection" {
  type        = string
  description = <<-EOT
    Cloud Build 2nd gen の GitHub 接続リソース名。
    例: projects/PROJECT/locations/REGION/connections/CONNECTION_NAME
    コンソールで一度作成し、その ID を渡す。
  EOT
}

variable "tfstate_bucket" {
  type        = string
  default     = ""
  description = "tfstate / plan 成果物用バケット。空なら PROJECT_ID-tfstate"
}

variable "tfstate_kms_key_id" {
  type        = string
  default     = ""
  description = <<-EOT
    tfstate バケットの CMEK 鍵 ID。空なら付与をスキップ。
    例: projects/PROJECT/locations/REGION/keyRings/measurement-tfstate/cryptoKeys/measurement-tfstate
  EOT
}

variable "create_alert_email_secret" {
  type        = bool
  default     = true
  description = "CI 用 alert_email Secret（空バージョンは手動で追加）を作成するか"
}

variable "create_iap_oauth_secret" {
  type        = bool
  default     = true
  description = "CI 用 IAP OAuth client secret 用 Secret を作成するか"
}
