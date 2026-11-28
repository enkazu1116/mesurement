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
    "iap.googleapis.com",
    "identitytoolkit.googleapis.com",
    "compute.googleapis.com",
  ])

  project            = var.project_id
  service            = each.value
  disable_on_destroy = false
}


# Identity Platform（Email/Password + 任意の SAML/OIDC）
module "identity_platform" {
  count  = var.enable_identity_platform ? 1 : 0
  source = "./modules/identity_platform"

  project_id               = var.project_id
  enable_email_password    = true
  enable_google_idp        = var.enable_google_idp
  google_idp_client_id     = var.google_idp_client_id
  google_idp_client_secret = var.google_idp_client_secret
  saml_providers           = var.saml_providers
  oidc_providers           = var.oidc_providers

  depends_on = [google_project_service.apis]
}

# システムが利用するサービスアカウント
resource "google_service_account" "mesurement_system_api" {
  account_id   = "mesurement-system-api" # pragma: allowlist secret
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

# Blazor Server 用ランタイム SA
resource "google_service_account" "app" {
  account_id   = "${var.project_id}-app"
  display_name = "Mesurement System App"
  description  = "Cloud Run runtime SA for Measurement System Blazor"

  depends_on = [google_project_service.apis]
}

resource "google_project_iam_member" "app_log_writer" {
  project = var.project_id
  role    = "roles/logging.logWriter"
  member  = "serviceAccount:${google_service_account.app.email}"
}

resource "google_project_iam_member" "app_metric_writer" {
  project = var.project_id
  role    = "roles/monitoring.metricWriter"
  member  = "serviceAccount:${google_service_account.app.email}"
}

resource "google_project_iam_member" "app_trace_agent" {
  project = var.project_id
  role    = "roles/cloudtrace.agent"
  member  = "serviceAccount:${google_service_account.app.email}"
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
resource "google_artifact_registry_repository" "mesurement-system-registry" { # pragma: allowlist secret
  location      = var.region
  repository_id = "mesurement-system-images" # pragma: allowlist secret
  description   = "Docker Repository for Measurement System"
  format        = "DOCKER"

  depends_on = [google_project_service.apis]
}

locals {
  api_service_name = "mesurement-system-api" # pragma: allowlist secret
  app_service_name = "${var.project_id}-app"
  api_image        = "${var.region}-docker.pkg.dev/${var.project_id}/${google_artifact_registry_repository.mesurement-system-registry.repository_id}/mesurement-system:${var.environment}" # pragma: allowlist secret
  app_image        = replace(local.api_image, ":${var.environment}", "-app:${var.environment}")
  # IAP aud は LB 作成後に output を見て iap_jwt_audience_override へ渡す（循環依存回避）
  iap_jwt_audience = var.iap_jwt_audience_override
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
  allow_unauthenticated = false

  cloud_sql_instances = [module.db.connection_name]

  env_vars = merge(
    {
      DB_HOST = module.db.unix_socket_path
      DB_USER = module.db.admin_user_name
      DB_NAME = module.db.database_name
      # ASP.NET Core: Storage:ImageBucket / Storage:PdfBucket
      Storage__ImageBucket = module.gcs_images.name
      Storage__PdfBucket   = module.gcs_pdfs.name
      IapJwt__Issuer       = "https://cloud.google.com/iap"
    },
    local.iap_jwt_audience != "" ? { IapJwt__Audience = local.iap_jwt_audience } : {}
  )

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
# Cloud Run Blazor Server（modules/blazor）
# Api__BaseUrl は同スタックの API URL を渡す（末尾 /api/）
module "blazor" {
  count  = var.deploy_cloud_run_web ? 1 : 0
  source = "./modules/blazor"

  name                  = local.app_service_name
  project_id            = var.project_id
  region                = var.region
  image                 = local.app_image
  service_account_email = google_service_account.app.email
  api_base_url          = "${trimsuffix(module.api[0].service_url, "/")}/api/"
  # Blazor も allUsers 禁止。IAP LB / Google Front End のみ invoker
  allow_unauthenticated = false
  ingress               = var.enable_iap_blazor ? "INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER" : "INGRESS_TRAFFIC_ALL"

  cpu           = var.web_cpu
  memory        = var.web_memory
  timeout       = var.web_timeout
  concurrency   = var.web_concurrency
  min_instances = var.web_min_instances
  max_instances = var.web_max_instances

  otel_resource_attributes = "service.namespace=measurement,deployment.environment=${var.environment}"

  depends_on = [
    module.api,
    google_project_iam_member.app_log_writer,
    google_project_iam_member.app_metric_writer,
    google_project_iam_member.app_trace_agent,
  ]
}

# Blazor SA → API Cloud Run（サービス間呼び出し）
resource "google_cloud_run_v2_service_iam_member" "api_invoker_from_blazor" {
  count = var.deploy_cloud_run ? 1 : 0

  project  = var.project_id
  location = var.region
  name     = module.api[0].service_name
  role     = "roles/run.invoker"
  member   = "serviceAccount:${google_service_account.app.email}"

  depends_on = [module.api]
}

# Blazor 前面: HTTPS LB + IAP（Identity Platform）
module "iap_blazor" {
  count  = var.deploy_cloud_run_web && var.enable_iap_blazor ? 1 : 0
  source = "./modules/iap_blazor"

  project_id              = var.project_id
  region                  = var.region
  name_prefix             = var.project_id
  cloud_run_service_name  = module.blazor[0].service_name
  domain                  = var.blazor_domain
  iap_oauth_client_id     = var.iap_oauth_client_id
  iap_oauth_client_secret = var.iap_oauth_client_secret
  iap_accessor_member     = var.iap_accessor_member

  depends_on = [
    module.blazor,
    module.identity_platform,
    google_project_service.apis,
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
      "serviceAccount:${google_service_account.app.email}",
    ]
  }
}
