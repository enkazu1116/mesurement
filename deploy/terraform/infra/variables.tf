variable "project_id" {
  type        = string
  description = "GCP project that will host GKE Autopilot and Cloud SQL."
  default     = "simple-compute-513316"
}

variable "region" {
  type        = string
  description = "Region for the Autopilot cluster and Cloud SQL."
  default     = "asia-northeast1"
}

variable "environment" {
  type        = string
  description = "Reliability profile: dev (cheap/stopped SQL), staging (backups on), prod (backups+PITR)."
  default     = "dev"

  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "environment must be one of: dev, staging, prod."
  }
}
