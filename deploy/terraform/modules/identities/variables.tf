variable "project_id" {
  type = string
}

variable "namespace" {
  type        = string
  description = "Kubernetes namespace used in Workload Identity members."
  default     = "measurement"
}
