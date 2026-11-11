variable "namespace" {
  type = string
}

variable "image" {
  type        = string
  description = "Primary/stable image (rolling, canary stable, or default for unused BG slot)."
}

variable "gcp_service_account" {
  type = string
}

variable "db_url" {
  type      = string
  sensitive = true
}

variable "jwt_secret" {
  type      = string
  sensitive = true
}

variable "sql_connection_name" {
  type = string
}

variable "otel_endpoint" {
  type        = string
  description = "OTLP gRPC endpoint for the in-cluster collector."
}

variable "release_strategy" {
  type        = string
  description = "rolling | canary | blue_green"
  default     = "rolling"

  validation {
    condition     = contains(["rolling", "canary", "blue_green"], var.release_strategy)
    error_message = "release_strategy must be rolling, canary, or blue_green."
  }
}

variable "replicas" {
  type        = number
  description = "Replicas for rolling active / blue-green active slot."
  default     = 1
}

variable "stable_replicas" {
  type        = number
  description = "Canary strategy: stable track replicas."
  default     = 2
}

variable "canary_replicas" {
  type        = number
  description = "Canary strategy: canary track replicas (traffic ≈ canary/(stable+canary))."
  default     = 1
}

variable "canary_image" {
  type        = string
  description = "Canary image. Defaults to image when empty."
  default     = ""
}

variable "active_slot" {
  type        = string
  description = "Blue/green active color receiving Service traffic."
  default     = "blue"

  validation {
    condition     = contains(["blue", "green"], var.active_slot)
    error_message = "active_slot must be blue or green."
  }
}

variable "blue_image" {
  type    = string
  default = ""
}

variable "green_image" {
  type    = string
  default = ""
}

variable "idle_replicas" {
  type        = number
  description = "Blue/green idle slot replicas (0 = cold, >=1 = warm standby)."
  default     = 0
}
