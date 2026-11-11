output "otel_service_account" {
  value = module.observability.otel_service_account
}

output "grafana_service_account" {
  value = module.observability.grafana_service_account
}

output "grafana_admin_password" {
  value     = module.observability.grafana_admin_password
  sensitive = true
}

output "monitoring_dashboard_id" {
  value = module.observability.monitoring_dashboard_id
}

output "otel_endpoint" {
  value = module.observability.otel_endpoint
}

output "notification_channel_ids" {
  value = module.observability.notification_channel_ids
}

output "budget_name" {
  value = module.observability.budget_name
}
