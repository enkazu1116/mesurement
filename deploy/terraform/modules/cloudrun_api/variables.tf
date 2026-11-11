variable "name" {
  type    = string
  default = "measurement-api"
}

variable "project_id" {
  type = string
}

variable "region" {
  type = string
}

variable "image" {
  type = string
}

variable "service_account_email" {
  type = string
}

variable "sql_connection_name" {
  type = string
}

variable "db_password" {
  type      = string
  sensitive = true
}

variable "jwt_secret" {
  type      = string
  sensitive = true
}

variable "network_name" {
  type        = string
  description = "VPC network name for Direct VPC egress (private Cloud SQL)."
}

variable "subnet_name" {
  type        = string
  description = "Subnet name for Direct VPC egress."
}

variable "allow_unauthenticated" {
  type        = bool
  description = "If true, grant allUsers run.invoker (app still uses JWT)."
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

variable "cpu" {
  type    = string
  default = "1"
}

variable "memory" {
  type    = string
  default = "512Mi"
}

variable "ingress" {
  type        = string
  description = "INGRESS_TRAFFIC_ALL | INGRESS_TRAFFIC_INTERNAL_ONLY | INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER"
  default     = "INGRESS_TRAFFIC_ALL"
}
