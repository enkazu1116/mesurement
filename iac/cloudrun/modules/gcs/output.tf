output "name" {
  value       = google_storage_bucket.this.name
  description = "GCS バケット名"
}

output "url" {
  value       = google_storage_bucket.this.url
  description = "GCS バケット URL"
}

output "self_link" {
  value       = google_storage_bucket.this.self_link
  description = "GCS バケット self_link"
}
