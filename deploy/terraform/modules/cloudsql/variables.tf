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

variable "tier" {
  type    = string
  default = "db-f1-micro"
}

variable "availability_type" {
  type    = string
  default = "ZONAL"
}

variable "activation_policy" {
  type        = string
  description = "ALWAYS keeps the instance up; NEVER stops it to save cost."
  default     = "NEVER"
}

variable "backup_enabled" {
  type    = bool
  default = false
}

variable "backup_start_time" {
  type        = string
  description = "UTC HH:MM for automated backups."
  default     = "18:00"
}

variable "backup_retained_count" {
  type    = number
  default = 7
}

variable "pitr_enabled" {
  type        = bool
  description = "Point-in-time recovery (extra storage cost)."
  default     = false
}

variable "disk_size_gb" {
  type    = number
  default = 10
}

variable "disk_autoresize" {
  type    = bool
  default = false
}
