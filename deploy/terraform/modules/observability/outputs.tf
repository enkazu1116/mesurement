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

output "otel_endpoint" {
  value = "http://otel-collector.${var.namespace}.svc.cluster.local:4317"
}

output "otel_service_name" {
  value = kubernetes_service.otel.metadata[0].name
}

output "grafana_service_name" {
  value = kubernetes_service.grafana.metadata[0].name
}

output "notification_channel_ids" {
  value = local.notification_channel_ids
}

output "budget_name" {
  value = try(google_billing_budget.measurement[0].name, null)
}
