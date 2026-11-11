output "project_id" {
  value = var.project_id
}

output "region" {
  value = var.region
}

output "environment" {
  value = var.environment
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

output "sql_instance_name" {
  value = module.cloudsql.instance_name
}

output "sql_backup_enabled" {
  value = module.cloudsql.backup_enabled
}

output "sql_activation_policy" {
  value = module.cloudsql.activation_policy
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

output "network_name" {
  value = module.network.network_name
}

output "subnet_name" {
  value = module.network.subnet_name
}

output "api_image" {
  value = module.registry.api_image
}

output "app_image" {
  value = module.registry.app_image
}
