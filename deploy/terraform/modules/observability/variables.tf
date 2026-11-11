variable "project_id" {
  type = string
}

variable "namespace" {
  type        = string
  description = "Kubernetes namespace that hosts apps and collectors."
}

variable "api_service_account_email" {
  type        = string
  description = "GSA email for the API workload (trace/log/metric writer)."
}

variable "app_service_account_email" {
  type        = string
  description = "GSA email for the Blazor workload (trace/log/metric writer)."
}

variable "cluster_name" {
  type        = string
  description = "GKE cluster name used in Monitoring filters."
  default     = "measurement"
}

variable "sql_instance_name" {
  type        = string
  description = "Cloud SQL instance name for DB alerts. Empty skips SQL alerts."
  default     = ""
}

variable "alert_email" {
  type        = string
  description = "Email notification channel. Empty skips email alerts."
  default     = ""
}

variable "alert_webhook_url" {
  type        = string
  description = "Slack incoming webhook (or other) URL. Empty skips webhook alerts."
  default     = ""
  sensitive   = true
}

variable "uptime_check_host" {
  type        = string
  description = "External hostname/IP of measurement-app LB for uptime checks. Empty skips."
  default     = ""
}

variable "billing_account_id" {
  type        = string
  description = "Billing account ID (XXXXXX-XXXXXX-XXXXXX) for budgets. Empty skips."
  default     = ""
}

variable "monthly_budget_amount" {
  type        = number
  description = "Monthly budget threshold in budget_currency units."
  default     = 15000
}

variable "budget_currency" {
  type    = string
  default = "JPY"
}
