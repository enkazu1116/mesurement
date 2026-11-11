output "repository_id" {
  value = google_artifact_registry_repository.apps.repository_id
}

output "api_image" {
  value = "${var.region}-docker.pkg.dev/${var.project_id}/${var.repository_id}/api:1"
}

output "app_image" {
  value = "${var.region}-docker.pkg.dev/${var.project_id}/${var.repository_id}/app:1"
}
