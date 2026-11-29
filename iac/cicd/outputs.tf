output "tf_ci_service_account_email" {
  value       = google_service_account.tf_ci.email
  description = "Cloud Build 実行用 Terraform CI SA"
}

output "tfstate_bucket" {
  value       = local.tfstate_bucket
  description = "tfstate / plan 成果物バケット"
}

output "cloudbuild_repository_id" {
  value       = google_cloudbuildv2_repository.github.id
  description = "Cloud Build 2nd gen リポジトリ ID"
}

output "trigger_plan_id" {
  value       = google_cloudbuild_trigger.tf_plan.id
  description = "iac-tf-plan トリガー ID"
}

output "trigger_apply_dev_id" {
  value       = google_cloudbuild_trigger.tf_apply_dev.id
  description = "iac-tf-apply-dev トリガー ID"
}

output "trigger_apply_prod_id" {
  value       = google_cloudbuild_trigger.tf_apply_prod.id
  description = "iac-tf-apply-prod トリガー ID（手動・承認必須）"
}

output "alert_email_secret_id" {
  value       = var.create_alert_email_secret ? google_secret_manager_secret.alert_email[0].secret_id : null
  description = "alert_email 用 Secret ID（バージョンは手動追加）"
}

output "app_deploy_service_account_email" {
  value       = google_service_account.app_deploy.email
  description = "アプリ build / deploy 用 Cloud Build SA"
}

output "trigger_app_ci_id" {
  value       = google_cloudbuild_trigger.app_ci.id
  description = "app-ci トリガー ID（PR: test + build）"
}

output "trigger_app_deploy_dev_id" {
  value       = google_cloudbuild_trigger.app_deploy_dev.id
  description = "app-deploy-dev トリガー ID"
}

output "trigger_app_deploy_prod_id" {
  value       = google_cloudbuild_trigger.app_deploy_prod.id
  description = "app-deploy-prod トリガー ID（手動・承認必須）"
}
