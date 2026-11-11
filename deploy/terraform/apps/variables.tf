variable "release_strategy" {
  type        = string
  description = "rolling | canary | blue_green — see deploy/RELEASE.md"
  default     = "rolling"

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

variable "api_canary_image" {
  type    = string
  default = ""
}

variable "app_canary_image" {
  type    = string
  default = ""
}

variable "active_slot" {
  type    = string
  default = "blue"
}

variable "api_blue_image" {
  type    = string
  default = ""
}

variable "api_green_image" {
  type    = string
  default = ""
}

variable "app_blue_image" {
  type    = string
  default = ""
}

variable "app_green_image" {
  type    = string
  default = ""
}

variable "idle_replicas" {
  type        = number
  description = "Warm standby replicas for the inactive blue/green slot."
  default     = 0
}
