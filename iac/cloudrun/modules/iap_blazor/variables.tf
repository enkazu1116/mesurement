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
