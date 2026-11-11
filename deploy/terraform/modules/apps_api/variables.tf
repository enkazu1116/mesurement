variable "namespace" {
  type = string
}

variable "image" {
  type = string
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
