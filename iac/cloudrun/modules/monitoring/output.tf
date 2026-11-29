output "notification_channel_id" {
  value       = google_monitoring_notification_channel.email.id
  description = "Monitoring notification channel ID"
}

output "billing_budget_name" {
  value       = try(google_billing_budget.monthly[0].name, null)
  description = "Cloud Billing Budget リソース名（未作成時は null）"
}
