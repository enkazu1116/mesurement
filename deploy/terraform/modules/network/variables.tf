variable "name" {
  type        = string
  description = "VPC / subnet name prefix."
}

variable "region" {
  type = string
}

variable "nodes_cidr" {
  type    = string
  default = "10.20.0.0/20"
}

variable "pods_cidr" {
  type    = string
  default = "10.40.0.0/14"
}

variable "services_cidr" {
  type    = string
  default = "10.80.0.0/20"
}

variable "psa_prefix_length" {
  type    = number
  default = 16
}
