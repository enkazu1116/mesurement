variable "project_id" {
  type        = string
  description = "GCP project ID"
}

variable "site_id" {
  type        = string
  default     = "mesurement-system-authui"
  description = "Firebase Hosting site ID"
}

variable "custom_domain" {
  type        = string
  default     = ""
  description = "公開ログイン用独自ドメイン（例: auth.example.com）。空なら未設定"
}
