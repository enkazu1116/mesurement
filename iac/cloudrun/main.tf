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
    "servicenetworking.googleapis.com",
    "cloudbilling.googleapis.com",
    "billingbudgets.googleapis.com",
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
  authorized_domains       = local.identity_authorized_domains

  depends_on = [google_project_service.apis]
}

# 公開ログイン UI（Firebase Hosting）。静的デプロイは repo の authui/
module "firebase_authui" {
  count  = var.enable_firebase_authui ? 1 : 0
  source = "./modules/firebase_authui"

  project_id    = var.project_id
  site_id       = var.firebase_authui_site_id
  custom_domain = var.firebase_authui_custom_domain

  depends_on = [google_project_service.apis]
}

# システムが利用するサービスアカウント（アカウント ID は環境付き・最大 30 文字）
resource "google_service_account" "mesurement_system_api" {
  account_id   = local.api_sa_account_id
  display_name = "Mesurement System API (${var.environment})"
  description  = "Cloud Run runtime SA for Measurement System API (${var.environment})"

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

# Cloud SQL IAM データベース認証（パスワードなしで Private IP へ接続）
resource "google_project_iam_member" "api_cloudsql_client" {
  project = var.project_id
  role    = "roles/cloudsql.client"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

resource "google_project_iam_member" "api_cloudsql_instance_user" {
  project = var.project_id
  role    = "roles/cloudsql.instanceUser"
  member  = "serviceAccount:${google_service_account.mesurement_system_api.email}"
}

# スキーマ移行（Cloud Run Jobs: ms-<env>-migrate）用 SA。DDL を持つのはこの SA だけ
resource "google_service_account" "migrator" {
  account_id   = local.migrator_sa_account_id
  display_name = "Mesurement System Migrator (${var.environment})"
  description  = "Cloud Run Job SA for EF Core migrations (${var.environment})"

  depends_on = [google_project_service.apis]
}

resource "google_project_iam_member" "migrator_roles" {
  for_each = toset([
    "roles/cloudsql.client",
    "roles/cloudsql.instanceUser",
    "roles/logging.logWriter",
  ])

  project = var.project_id
  role    = each.value
  member  = "serviceAccount:${google_service_account.migrator.email}"
}

# Blazor Server 用ランタイム SA
resource "google_service_account" "app" {
  account_id   = local.app_sa_account_id
  display_name = "Mesurement System App (${var.environment})"
  description  = "Cloud Run runtime SA for Measurement System Blazor (${var.environment})"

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


# _Default バケットの保持期間（プロジェクト共通のため、1 ステージのみが管理する）
resource "google_logging_project_bucket_config" "default" {
  count = var.manage_default_log_bucket ? 1 : 0

  project        = var.project_id
  location       = "global"
  bucket_id      = "_Default"
  retention_days = var.log_retention_days

  depends_on = [google_project_service.apis]
}

# Artifact Registry（ステージごとにリポジトリを分離）
resource "google_artifact_registry_repository" "mesurement-system-registry" { # pragma: allowlist secret
  location      = var.region
  repository_id = local.artifact_registry_id
  description   = "Docker Repository for Measurement System (${var.environment})"
  format        = "DOCKER"

  depends_on = [google_project_service.apis]
}

locals {
  # 同一 GCP プロジェクト上でも stage 衝突しないよう ms-<env> で揃える
  name_prefix            = "ms-${var.environment}"
  api_service_name       = "${local.name_prefix}-api"
  app_service_name       = "${local.name_prefix}-app"
  api_sa_account_id      = "${local.name_prefix}-api"
  app_sa_account_id      = "${local.name_prefix}-app"
  migrator_sa_account_id = "${local.name_prefix}-migrator"
  migrate_job_name       = "${local.name_prefix}-migrate"
  artifact_registry_id   = "${local.name_prefix}-images"
  db_instance_name       = var.db_instance_name != "" ? var.db_instance_name : "${local.name_prefix}-db"
  network_name           = "${local.name_prefix}-vpc"
  subnet_name            = "${local.name_prefix}-subnet"
  psa_range_name         = "${local.name_prefix}-psa"
  subnet_cidr = var.network_subnet_cidr != "" ? var.network_subnet_cidr : (
    var.environment == "prod" ? "10.20.0.0/24" : "10.10.0.0/24"
  )
  gcs_images_name = "${var.project_id}-${local.name_prefix}-images"
  gcs_pdfs_name   = "${var.project_id}-${local.name_prefix}-pdfs"

  api_image      = "${var.region}-docker.pkg.dev/${var.project_id}/${google_artifact_registry_repository.mesurement-system-registry.repository_id}/mesurement-system:${var.environment}" # pragma: allowlist secret
  app_image      = replace(local.api_image, ":${var.environment}", "-app:${var.environment}")
  migrator_image = replace(local.api_image, ":${var.environment}", "-migrator:${var.environment}")
  # IAP aud は LB 作成後に output を見て iap_jwt_audience_override へ渡す（循環依存回避）
  iap_jwt_audience = var.iap_jwt_audience_override

  # Identity Platform 認可ドメイン（Firebase Hosting / アプリ独自ドメイン）
  manage_identity_authorized_domains = (
    var.enable_firebase_authui
    || var.firebase_authui_custom_domain != ""
    || length(var.identity_authorized_domains_extra) > 0
  )
  identity_authorized_domains = local.manage_identity_authorized_domains ? distinct(compact(concat(
    [
      "localhost",
      "iap.googleapis.com",
      "${var.project_id}.firebaseapp.com",
      "${var.project_id}.web.app",
      "${var.firebase_authui_site_id}.web.app",
      "${var.firebase_authui_site_id}.firebaseapp.com",
    ],
    var.blazor_domain != "" ? [var.blazor_domain] : [],
    var.firebase_authui_custom_domain != "" ? [var.firebase_authui_custom_domain] : [],
    var.identity_authorized_domains_extra,
  ))) : []
}

data "google_project" "this" {
  project_id = var.project_id
}

# Cloud SQL Private IP + Cloud Run Direct VPC egress 用ネットワーク
module "network" {
  source = "./modules/network"

  project_id     = var.project_id
  region         = var.region
  network_name   = local.network_name
  subnet_name    = local.subnet_name
  subnet_cidr    = local.subnet_cidr
  psa_range_name = local.psa_range_name

  depends_on = [google_project_service.apis]
}

# Direct VPC egress: Cloud Run Service Agent に Network User を付与
resource "google_project_iam_member" "cloudrun_network_user" {
  project = var.project_id
  role    = "roles/compute.networkUser"
  member  = "serviceAccount:service-${data.google_project.this.number}@serverless-robot-prod.iam.gserviceaccount.com"

  depends_on = [google_project_service.apis]
}

module "db" {
  source = "./modules/db"

  project_id          = var.project_id
  region              = var.region
  instance_name       = local.db_instance_name
  tier                = var.db_tier
  deletion_protection = var.db_deletion_protection
  backup_enabled      = var.db_backup_enabled
  private_network_id  = module.network.network_id

  # パスワードなしで接続する IAM DB ユーザー（論理名 → SA）
  iam_service_account_emails = {
    api      = google_service_account.mesurement_system_api.email
    migrator = google_service_account.migrator.email
  }

  # PSA（VPC peering）完了後に Private IP インスタンスを作成
  depends_on = [
    google_project_service.apis,
    module.network,
  ]
}

# アプリケーション用 GCS（画像 / PDF）
# アプリ設定: Storage:ImageBucket / Storage:PdfBucket
module "gcs_images" {
  source = "./modules/gcs"

  project_id                    = var.project_id
  name                          = local.gcs_images_name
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
  name                          = local.gcs_pdfs_name
  location                      = var.region
  environment                   = var.environment
  purpose                       = "pdfs"
  runtime_service_account_email = google_service_account.mesurement_system_api.email
  force_destroy                 = var.environment != "prod"

  depends_on = [google_project_service.apis]
}

# Cloud Run API（モジュール化）
# SA / IAM / Artifact Registry はルート側で管理し、email・image を渡す
# Cloud SQL は Auth Proxy（Unix socket）+ Direct VPC egress で Private IP に接続
module "api" {
  count  = var.deploy_cloud_run ? 1 : 0
  source = "./modules/server"

  name                  = local.api_service_name
  project_id            = var.project_id
  region                = var.region
  image                 = local.api_image
  service_account_email = google_service_account.mesurement_system_api.email
  allow_unauthenticated = false

  # Auth Proxy は使わず、Direct VPC egress で Cloud SQL の Private IP へ直接接続する
  cloud_sql_instances = []
  vpc_network         = module.network.network_name
  vpc_subnetwork      = module.network.subnet_name

  env_vars = merge(
    {
      # ASP.NET Core: Storage:ImageBucket / Storage:PdfBucket
      Storage__ImageBucket = module.gcs_images.name
      Storage__PdfBucket   = module.gcs_pdfs.name
      IapJwt__Issuer       = "https://cloud.google.com/iap"
      # Cloud SQL IAM DB 認証（Private IP 直結・トークンをパスワードとして使用）
      Database__UseIamAuth = "true"
      Database__Host       = module.db.private_ip_address
      Database__Name       = module.db.database_name
      Database__User       = module.db.iam_user_names["api"]
    },
    local.iap_jwt_audience != "" ? { IapJwt__Audience = local.iap_jwt_audience } : {}
  )


  depends_on = [
    module.db,
    module.network,
    module.gcs_images,
    module.gcs_pdfs,
    google_project_iam_member.api_log_writer,
    google_project_iam_member.api_metric_writer,
    google_project_iam_member.api_trace_agent,
    google_project_iam_member.api_cloudsql_client,
    google_project_iam_member.api_cloudsql_instance_user,
    google_project_iam_member.cloudrun_network_user,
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
  # IAP 無効時はブラウザ直アクセス用に allUsers を許可。IAP 有効時は LB 経由のみ。
  allow_unauthenticated = !var.enable_iap_blazor
  ingress               = var.enable_iap_blazor ? "INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER" : "INGRESS_TRAFFIC_ALL"

  cpu           = var.web_cpu
  memory        = var.web_memory
  timeout       = var.web_timeout
  concurrency   = var.web_concurrency
  min_instances = var.web_min_instances
  max_instances = var.web_max_instances

  otel_resource_attributes = "service.namespace=measurement,deployment.environment=${var.environment}"
  # API と同じ Collector 設定でサイドカーを同居させる（これが無いと Blazor のテレメトリは送られない）
  otel_collector_config = file("${path.module}/modules/server/otel_collector_config.yaml")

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
  name_prefix             = local.name_prefix
  cloud_run_service_name  = module.blazor[0].service_name
  domain                  = var.blazor_domain
  iap_oauth_client_id     = var.iap_oauth_client_id
  iap_oauth_client_secret = var.iap_oauth_client_secret
  iap_accessor_member     = var.iap_accessor_member
  gcip_login_page_uri     = var.gcip_login_page_uri
  gcip_tenant_ids         = var.gcip_tenant_ids

  enable_cloud_armor               = var.enable_cloud_armor
  waf_preview_mode                 = var.cloud_armor_waf_preview
  waf_sensitivity                  = var.cloud_armor_waf_sensitivity
  rate_limit_requests_per_interval = var.cloud_armor_rate_limit_rpm
  rate_limit_interval_sec          = 60
  enable_adaptive_protection       = var.cloud_armor_adaptive_protection
  cloud_armor_verbose_logging      = var.environment == "dev"

  depends_on = [
    module.blazor,
    module.identity_platform,
    google_project_service.apis,
  ]
}


module "monitoring" {
  source = "./modules/monitoring"

  project_id               = var.project_id
  region                   = var.region
  service_name             = local.api_service_name
  app_service_name         = var.deploy_cloud_run_web ? local.app_service_name : ""
  migrate_job_name         = var.deploy_cloud_run ? local.migrate_job_name : ""
  api_service_url          = var.deploy_cloud_run ? module.api[0].service_url : ""
  enable_uptime_check      = var.enable_uptime_check
  enable_slo               = var.enable_slo
  slo_availability_goal    = var.slo_availability_goal
  environment              = var.environment
  alert_email              = var.alert_email
  alert_latency_p95_ms     = var.alert_latency_p95_ms
  alert_5xx_count          = var.alert_5xx_count
  alert_startup_latency_ms = var.alert_startup_latency_ms
  billing_account_id       = var.billing_account_id
  monthly_budget_amount    = var.monthly_budget_amount
  budget_currency          = var.budget_currency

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

# Audit Config（プロジェクト共通のため、1 ステージのみが管理する）
resource "google_project_iam_audit_config" "cloud_run" {
  count = var.manage_project_audit_config ? 1 : 0

  project = var.project_id
  service = "run.googleapis.com"

  audit_log_config {
    log_type = "ADMIN_READ"
  }

  audit_log_config {
    log_type = "DATA_WRITE"
  }

  # このステージのランタイム SA の読み取りノイズを除外
  audit_log_config {
    log_type = "DATA_READ"
    exempted_members = [
      "serviceAccount:${google_service_account.mesurement_system_api.email}",
      "serviceAccount:${google_service_account.app.email}",
    ]
  }
}
