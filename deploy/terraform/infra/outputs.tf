output "project_id" {
  value = var.project_id
}

output "region" {
  value = var.region
}

output "namespace" {
  value = "measurement"
}

output "cluster_name" {
  value = module.gke.name
}

output "cluster_endpoint" {
  value = module.gke.endpoint
}

output "cluster_ca_certificate" {
  value     = module.gke.ca_certificate
  sensitive = true
}

output "sql_connection_name" {
  value = module.cloudsql.connection_name
}

output "db_password" {
  value     = random_password.db.result
  sensitive = true
}

output "jwt_secret" {
  value     = random_password.jwt.result
  sensitive = true
}

output "api_service_account" {
  value = module.identities.api_email
}

output "app_service_account" {
  value = module.identities.app_email
}

output "api_image" {
  value = module.registry.api_image
}

output "app_image" {
  value = module.registry.app_image
}
