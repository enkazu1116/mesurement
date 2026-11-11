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
