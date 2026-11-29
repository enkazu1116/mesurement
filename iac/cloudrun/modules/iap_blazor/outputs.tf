output "lb_ip" {
  value       = google_compute_global_address.blazor.address
  description = "Blazor HTTPS LB IP"
}

output "https_url" {
  value       = "https://${var.domain}"
  description = "Blazor public HTTPS URL（DNS を LB IP に向ける）"
}

output "backend_service_name" {
  value       = google_compute_backend_service.blazor.name
  description = "Backend service name"
}

output "iap_audience" {
  value       = "/projects/${data.google_project.this.number}/iap_web/compute/services/${google_compute_backend_service.blazor.generated_id}"
  description = "API が検証すべき IAP JWT aud"
}

output "cloud_armor_policy_name" {
  value       = try(google_compute_security_policy.blazor[0].name, null)
  description = "Cloud Armor security policy 名（無効時は null）"
}
