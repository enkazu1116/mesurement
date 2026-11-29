output "network_id" {
  value       = google_compute_network.this.id
  description = "VPC ネットワーク ID（Cloud SQL private_network 用）"
}

output "network_name" {
  value       = google_compute_network.this.name
  description = "VPC ネットワーク名"
}

output "network_self_link" {
  value       = google_compute_network.this.self_link
  description = "VPC self_link"
}

output "subnet_name" {
  value       = google_compute_subnetwork.cloudrun.name
  description = "Cloud Run Direct VPC egress 用サブネット名"
}

output "subnet_self_link" {
  value       = google_compute_subnetwork.cloudrun.self_link
  description = "サブネット self_link"
}

output "psa_connection_id" {
  value       = google_service_networking_connection.psa.id
  description = "Private Service Access 接続 ID（Cloud SQL 作成前の依存用）"
}
