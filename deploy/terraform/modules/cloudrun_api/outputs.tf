output "uri" {
  value = google_cloud_run_v2_service.api.uri
}

output "name" {
  value = google_cloud_run_v2_service.api.name
}

output "api_base_url" {
  description = "Base URL for Blazor Api__BaseUrl (includes /api/)."
  value       = "${trimsuffix(google_cloud_run_v2_service.api.uri, "/")}/api/"
}
