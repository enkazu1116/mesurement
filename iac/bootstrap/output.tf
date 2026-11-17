output "bucket_name" {
  value       = google_storage_bucket.tfstate.name
  description = "Name of the tfstate bucket"
}

output "bucket_url" {
  value       = google_storage_bucket.tfstate.url
  description = "URL of the tfstate bucket"
}

output "uba_enabled" {
  value       = google_storage_bucket.tfstate.uniform_bucket_level_access
  description = "Status of uniform bucket-level access"
}

output "cmek_key_id" {
  value       = google_kms_crypto_key.tfstate.id
  description = "CMEK crypto key used by the tfstate bucket"
}
