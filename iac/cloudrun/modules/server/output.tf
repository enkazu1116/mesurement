# 親リソースが利用する出力内容

output "service_name" {
  value       = google_cloud_run_v2_service.this.name
  description = "Cloud Run サービス名"
}

output "location" {
  value       = google_cloud_run_v2_service.this.location
  description = "Cloud Run リージョン"
}

output "service_url" {
  value       = google_cloud_run_v2_service.this.uri
  description = "Cloud Run サービスの URL"
}

output "service_id" {
  value       = google_cloud_run_v2_service.this.id
  description = "Cloud Run サービスの ID"
}
