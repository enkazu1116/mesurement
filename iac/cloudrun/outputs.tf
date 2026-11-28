output "service_url" {
  value       = var.deploy_cloud_run ? module.api[0].service_url : "Not deployed yet"
  description = "URL of the Cloud Run service"
}

output "google_artifact_registry_url" {
  value       = local.api_image
  description = "Google Artifact Registry URL"
}

output "runtime_service_account" {
  value       = google_service_account.mesurement_system_api.email
  description = "Cloud Run runtime service account (Logging / Trace / Metrics)"
}

output "alert_notification_channel" {
  value       = module.monitoring.notification_channel_id
  description = "Monitoring notification channel ID"
}

output "cloud_sql_connection_name" {
  value       = module.db.connection_name
  description = "Cloud SQL connection name for Auth Proxy"
}

output "cloud_sql_database_name" {
  value       = module.db.database_name
  description = "Cloud SQL database name"
}

output "db_admin_password_secret_id" {
  value       = module.db.admin_password_secret_id
  description = "Secret Manager secret_id for DB admin password"
}

output "gcs_image_bucket" {
  value       = module.gcs_images.name
  description = "Application image bucket (Storage:ImageBucket)"
}

output "gcs_pdf_bucket" {
  value       = module.gcs_pdfs.name
  description = "Application PDF bucket (Storage:PdfBucket)"
}
