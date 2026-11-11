variable "allow_unauthenticated" {
  type        = bool
  description = "Public run.invoker (API still authenticates with JWT)."
  default     = true
}

variable "min_instances" {
  type    = number
  default = 0
}

variable "max_instances" {
  type    = number
  default = 10
}

variable "ingress" {
  type    = string
  default = "INGRESS_TRAFFIC_ALL"
}
