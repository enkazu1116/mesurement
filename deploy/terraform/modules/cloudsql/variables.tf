variable "name" {
  type    = string
  default = "measurement-pg"
}

variable "region" {
  type = string
}

variable "network_id" {
  type = string
}

variable "database_name" {
  type    = string
  default = "mss_db"
}

variable "database_user" {
  type    = string
  default = "measurement"
}

variable "database_password" {
  type      = string
  sensitive = true
}
