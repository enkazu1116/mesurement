output "project_id" {
  value = var.project_id
}

output "region" {
  value = var.region
}

output "cluster_name" {
  value = google_container_cluster.autopilot.name
}

output "cluster_endpoint" {
  value = google_container_cluster.autopilot.endpoint
}

output "cluster_ca_certificate" {
  value     = google_container_cluster.autopilot.master_auth[0].cluster_ca_certificate
  sensitive = true
}

output "sql_connection_name" {
  value = google_sql_database_instance.postgres.connection_name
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
  value = google_service_account.api.email
}

output "app_service_account" {
  value = google_service_account.app.email
}

output "otel_service_account" {
  value = google_service_account.otel.email
}

output "grafana_service_account" {
  value = google_service_account.grafana.email
}

output "grafana_admin_password" {
  value     = random_password.grafana.result
  sensitive = true
}

output "monitoring_dashboard_id" {
  value = google_monitoring_dashboard.measurement.id
}

output "api_image" {
  value = "${var.region}-docker.pkg.dev/${var.project_id}/measurement/api:1"
}

output "app_image" {
  value = "${var.region}-docker.pkg.dev/${var.project_id}/measurement/app:1"
}
