output "api_email" {
  value = google_service_account.api.email
}

output "app_email" {
  value = google_service_account.app.email
}
