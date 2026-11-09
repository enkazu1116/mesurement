variable "project_id" {
  type        = string
  description = "GCP project that will host GKE Autopilot and Cloud SQL."
  default     = "simple-compute-513316"
}

variable "region" {
  type        = string
  description = "Region for the Autopilot cluster and the zonal (non-HA) Cloud SQL instance."
  default     = "asia-northeast1"
}
