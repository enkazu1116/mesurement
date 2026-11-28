# Google Cloud APIの有効化
# Artifact Registry
# Cloud Logging
# Cloud Trace
# Cloud Monitoring
# IAM
# Cloud SQL
# Secret Manager
# Cloud Storage
resource "google_project_service" "apis" {
  for_each = toset([
    "run.googleapis.com",
    "artifactregistry.googleapis.com",
    "logging.googleapis.com",
    "cloudtrace.googleapis.com",
    "monitoring.googleapis.com",
    "iam.googleapis.com",
    "sqladmin.googleapis.com",
    "secretmanager.googleapis.com",
    "storage.googleapis.com",
  ])

  project            = var.project_id
  service            = each.value
  disable_on_destroy = false
}

# システムが利用するサービスアカウント
resource "google_service_account" "mesurement_system_api" {
  account_id   = "mesurement-system-api"
  display_name = "Mesurement System API"
  description  = "Cloud Run runtime SA for Measurement System API"

  depends_on = [google_project_service.apis]
}

# 上記サービスアカウントにログ書き込み権限を付与
resource "google_project_iam_member" "api_log_writer" {
  project = var.project_id
  role    = "roles/logging.logWriter"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# 上記サービスアカウントにメトリクス書き込み権限を付与
resource "google_project_iam_member" "api_metric_writer" {
  project = var.project_id
  role    = "roles/monitoring.metricWriter"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# 上記サービスアカウントにTraceエージェント権限を付与
resource "google_project_iam_member" "api_trace_agent" {
  project = var.project_id
  role    = "roles/cloudtrace.agent"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# Cloud SQL Auth Proxy（Cloud Run 組み込みコネクタ）用
resource "google_project_iam_member" "api_cloudsql_client" {
  project = var.project_id
  role    = "roles/cloudsql.client"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# _Default バケットの保持期間を定義
# ログを保持するバケットでシンクするバケットとは別
resource "google_logging_project_bucket_config" "default" {
  project        = var.project_id
  location       = "global"
  bucket_id      = "_Default"
  retention_days = var.log_retention_days

  depends_on = [google_project_service.apis]
}

# Artifact Registryリポジトリを作成
resource "google_artifact_registry_repository" "mesurement-system-registry" {
  location      = var.region
  repository_id = "mesurement-system-images"
  description   = "Docker Repository for Measurement System"
  format        = "DOCKER"

  depends_on = [google_project_service.apis]
}

locals {
  api_service_name = "mesurement-system-api"
  api_image        = "${var.region}-docker.pkg.dev/${var.project_id}/${google_artifact_registry_repository.mesurement-system-registry.repository_id}/mesurement-system:${var.environment}"
}

module "db" {
  source = "./modules/db"

  project_id = var.project_id
  region     = var.region

  depends_on = [google_project_service.apis]
}

# アプリケーション用 GCS（画像 / PDF）
# アプリ設定: Storage:ImageBucket / Storage:PdfBucket
module "gcs_images" {
  source = "./modules/gcs"

  project_id                    = var.project_id
  name                          = "${var.project_id}-measurement-images"
  location                      = var.region
  environment                   = var.environment
  purpose                       = "images"
  runtime_service_account_email = google_service_account.mesurement_system_api.email
  force_destroy                 = var.environment != "prod"

  depends_on = [google_project_service.apis]
}

module "gcs_pdfs" {
  source = "./modules/gcs"

  project_id                    = var.project_id
  name                          = "${var.project_id}-measurement-pdfs"
  location                      = var.region
  environment                   = var.environment
  purpose                       = "pdfs"
  runtime_service_account_email = google_service_account.mesurement_system_api.email
  force_destroy                 = var.environment != "prod"

  depends_on = [google_project_service.apis]
}

# Cloud Run ランタイム SA が DB パスワード Secret を読めるようにする
resource "google_secret_manager_secret_iam_member" "api_admin_password" {
  project   = var.project_id
  secret_id = module.db.admin_password_secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

resource "google_secret_manager_secret_iam_member" "api_member_password" {
  project   = var.project_id
  secret_id = module.db.member_password_secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# Cloud Run API（モジュール化）
# SA / IAM / Artifact Registry はルート側で管理し、email・image を渡す
# Cloud SQL は Auth Proxy（Unix socket）で接続
module "api" {
  count  = var.deploy_cloud_run ? 1 : 0
  source = "./modules/server"

  name                  = local.api_service_name
  project_id            = var.project_id
  region                = var.region
  image                 = local.api_image
  service_account_email = google_service_account.mesurement_system_api.email
  allow_unauthenticated = true

  cloud_sql_instances = [module.db.connection_name]

  env_vars = {
    DB_HOST = module.db.unix_socket_path
    DB_USER = module.db.admin_user_name
    DB_NAME = module.db.database_name
    # ASP.NET Core: Storage:ImageBucket / Storage:PdfBucket
    Storage__ImageBucket = module.gcs_images.name
    Storage__PdfBucket   = module.gcs_pdfs.name
  }

  secret_env_vars = {
    DB_PASSWORD = {
      secret = module.db.admin_password_secret_id
    }
  }

  depends_on = [
    module.db,
    module.gcs_images,
    module.gcs_pdfs,
    google_project_iam_member.api_log_writer,
    google_project_iam_member.api_metric_writer,
    google_project_iam_member.api_trace_agent,
    google_project_iam_member.api_cloudsql_client,
    google_secret_manager_secret_iam_member.api_admin_password,
  ]
}

module "monitoring" {
  source = "./modules/monitoring"

  project_id               = var.project_id
  service_name             = local.api_service_name
  environment              = var.environment
  alert_email              = var.alert_email
  alert_latency_p95_ms     = var.alert_latency_p95_ms
  alert_5xx_count          = var.alert_5xx_count
  alert_startup_latency_ms = var.alert_startup_latency_ms

  depends_on = [google_project_service.apis]
}

# 既存 Monitoring リソースをモジュール配下へ移す（destroy/recreate を避ける）
moved {
  from = google_monitoring_notification_channel.email
  to   = module.monitoring.google_monitoring_notification_channel.email
}

moved {
  from = google_monitoring_alert_policy.api_error_logs
  to   = module.monitoring.google_monitoring_alert_policy.api_error_logs
}

moved {
  from = google_monitoring_alert_policy.api_latency
  to   = module.monitoring.google_monitoring_alert_policy.api_latency
}

moved {
  from = google_monitoring_alert_policy.api_5xx
  to   = module.monitoring.google_monitoring_alert_policy.api_5xx
}

moved {
  from = google_monitoring_alert_policy.api_startup_latency
  to   = module.monitoring.google_monitoring_alert_policy.api_startup_latency
}

moved {
  from = google_monitoring_alert_policy.api_startup_failure
  to   = module.monitoring.google_monitoring_alert_policy.api_startup_failure
}

# Audit Configを作成
# すべてのサービスはログ量・コストが大きいため、Cloud Runを対象とする
resource "google_project_iam_audit_config" "cloud_run" {
  project = var.project_id
  service = "run.googleapis.com"

  audit_log_config {
    log_type = "ADMIN_READ"
  }

  audit_log_config {
    log_type = "DATA_WRITE"
  }

  # システムが利用するサービスアカウントの読み取りノイズを除外
  audit_log_config {
    log_type = "DATA_READ"
    exempted_members = [
      "serviceAccount:${google_service_account.mesurement_system_api.email}",
    ]
  }
}
