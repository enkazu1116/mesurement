variable "alert_email" {
  type        = string
  description = "Email for Monitoring alert notifications."
  default     = ""
}

variable "alert_webhook_url" {
  type        = string
  description = "Slack (or other) incoming webhook URL for alerts."
  default     = ""
  sensitive   = true
}

variable "uptime_check_host" {
  type        = string
  description = "Public host/IP of measurement-app LoadBalancer for uptime checks."
  default     = ""
}

variable "billing_account_id" {
  type        = string
  description = "Billing account for monthly budget alerts (XXXXXX-XXXXXX-XXXXXX)."
  default     = ""
}

variable "monthly_budget_amount" {
  type    = number
  default = 15000
}

variable "budget_currency" {
  type    = string
  default = "JPY"
}
