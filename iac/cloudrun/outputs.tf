output "environment" {
  value       = var.environment
  description = "ステージ名（dev | prod）"
}

output "name_prefix" {
  value       = local.name_prefix
  description = "リソース名プレフィックス（ms-<env>）"
}

output "service_url" {
  value       = var.deploy_cloud_run ? module.api[0].service_url : "Not deployed yet"
  description = "URL of the Cloud Run API service"
}

output "api_base_url" {
  value       = var.deploy_cloud_run ? "${trimsuffix(module.api[0].service_url, "/")}/api/" : "Not deployed yet"
  description = "Blazor Api__BaseUrl（末尾 /api/）"
}

output "web_service_url" {
  value       = var.deploy_cloud_run_web ? module.blazor[0].service_url : "Not deployed yet"
  description = "URL of the Cloud Run Blazor service"
}

output "app_base_url" {
  value       = var.deploy_cloud_run_web ? module.blazor[0].app_base_url : "Not deployed yet"
  description = "Blazor UI URL（PathBase /MeasurementSystem）"
}

output "google_artifact_registry_url" {
  value       = local.api_image
  description = "Google Artifact Registry URL (API image)"
}

output "google_artifact_registry_app_url" {
  value       = local.app_image
  description = "Google Artifact Registry URL (Blazor image)"
}

output "runtime_service_account" {
  value       = google_service_account.mesurement_system_api.email
  description = "Cloud Run API runtime service account (Logging / Trace / Metrics / Cloud SQL)"
}

output "app_runtime_service_account" {
  value       = google_service_account.app.email
  description = "Cloud Run Blazor runtime service account (Logging / Trace / Metrics)"
}

output "alert_notification_channel" {
  value       = module.monitoring.notification_channel_id
  description = "Monitoring notification channel ID"
}

output "billing_budget_name" {
  value       = module.monitoring.billing_budget_name
  description = "Cloud Billing Budget 名（billing_account_id 未指定時は null）"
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

output "db_iam_user_names" {
  value       = module.db.iam_user_names
  description = "IAM DB ユーザー名（api / migrator）"
}

output "vpc_network_name" {
  value       = module.network.network_name
  description = "VPC network for Cloud SQL Private IP / Cloud Run Direct VPC"
}

output "vpc_subnet_name" {
  value       = module.network.subnet_name
  description = "Subnet for Cloud Run Direct VPC egress"
}

output "gcs_image_bucket" {
  value       = module.gcs_images.name
  description = "Application image bucket (Storage:ImageBucket)"
}

output "gcs_pdf_bucket" {
  value       = module.gcs_pdfs.name
  description = "Application PDF bucket (Storage:PdfBucket)"
}

output "blazor_lb_ip" {
  value       = var.enable_iap_blazor && var.deploy_cloud_run_web ? module.iap_blazor[0].lb_ip : "IAP LB not enabled"
  description = "Blazor HTTPS LB IP（DNS を向けて証明書を発行）"
}

output "blazor_https_url" {
  value       = var.enable_iap_blazor && var.deploy_cloud_run_web ? module.iap_blazor[0].https_url : "IAP LB not enabled"
  description = "Blazor public HTTPS URL（IAP 保護）"
}

output "iap_jwt_audience" {
  value       = var.enable_iap_blazor && var.deploy_cloud_run_web ? module.iap_blazor[0].iap_audience : "IAP LB not enabled"
  description = "API の IapJwt__Audience に設定する値（iap_jwt_audience_override へ渡す）"
}

output "cloud_armor_policy_name" {
  value       = var.enable_iap_blazor && var.deploy_cloud_run_web && var.enable_cloud_armor ? module.iap_blazor[0].cloud_armor_policy_name : null
  description = "Cloud Armor security policy 名"
}

output "firebase_authui_url" {
  value       = var.enable_firebase_authui ? module.firebase_authui[0].login_page_uri_hint : "Firebase authui not enabled"
  description = "公開ログイン URL（GCIP_LOGIN_PAGE_URI に設定）"
}

output "firebase_authui_site_id" {
  value       = var.enable_firebase_authui ? module.firebase_authui[0].site_id : "Firebase authui not enabled"
  description = "Firebase Hosting site ID"
}

output "migrate_job_name" {
  value       = var.deploy_cloud_run ? google_cloud_run_v2_job.migrate[0].name : null
  description = "スキーマ移行ジョブ名（Cloud Build から実行）"
}
