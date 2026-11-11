variable "namespace" {
  type = string
}

variable "image" {
  type = string
}

variable "gcp_service_account" {
  type = string
}

variable "api_base_url" {
  type = string
}

variable "otel_endpoint" {
  type = string
}

variable "release_strategy" {
  type    = string
  default = "rolling"

  validation {
    condition     = contains(["rolling", "canary", "blue_green"], var.release_strategy)
    error_message = "release_strategy must be rolling, canary, or blue_green."
  }
}

variable "replicas" {
  type    = number
  default = 1
}

variable "stable_replicas" {
  type    = number
  default = 2
}

variable "canary_replicas" {
  type    = number
  default = 1
}

variable "canary_image" {
  type    = string
  default = ""
}

variable "active_slot" {
  type    = string
  default = "blue"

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
  type    = number
  default = 0
}
