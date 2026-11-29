/**
 * Blazor Cloud Run 前面の External HTTPS LB + IAP。
 * Identity Platform（外部 ID）前提。OAuth client は variables で渡す。
 */

data "google_project" "this" {
  project_id = var.project_id
}

resource "google_compute_global_address" "blazor" {
  name    = "${var.name_prefix}-blazor-ip"
  project = var.project_id
}

resource "google_compute_region_network_endpoint_group" "blazor" {
  name                  = "${var.name_prefix}-blazor-neg"
  project               = var.project_id
  region                = var.region
  network_endpoint_type = "SERVERLESS"

  cloud_run {
    service = var.cloud_run_service_name
  }
}

resource "google_compute_backend_service" "blazor" {
  name                  = "${var.name_prefix}-blazor-bes"
  project               = var.project_id
  protocol              = "HTTP"
  load_balancing_scheme = "EXTERNAL_MANAGED"
  # Serverless NEG では timeout_sec を設定できない（API が拒否する）
  security_policy = var.enable_cloud_armor ? google_compute_security_policy.blazor[0].id : null

  backend {
    group = google_compute_region_network_endpoint_group.blazor.id
  }

  iap {
    enabled              = true
    oauth2_client_id     = var.iap_oauth_client_id
    oauth2_client_secret = var.iap_oauth_client_secret
  }

  log_config {
    enable = true
  }
}

resource "google_compute_url_map" "blazor" {
  name            = "${var.name_prefix}-blazor-urlmap"
  project         = var.project_id
  default_service = google_compute_backend_service.blazor.id
}

resource "google_compute_managed_ssl_certificate" "blazor" {
  # ドメイン変更時に create_before_destroy できるよう name にハッシュを含める
  name    = "${var.name_prefix}-blazor-cert-${substr(md5(var.domain), 0, 8)}"
  project = var.project_id

  managed {
    domains = [var.domain]
  }

  lifecycle {
    create_before_destroy = true
  }
}

resource "google_compute_target_https_proxy" "blazor" {
  name             = "${var.name_prefix}-blazor-https"
  project          = var.project_id
  url_map          = google_compute_url_map.blazor.id
  ssl_certificates = [google_compute_managed_ssl_certificate.blazor.id]
}

resource "google_compute_global_forwarding_rule" "blazor" {
  name                  = "${var.name_prefix}-blazor-https-fr"
  project               = var.project_id
  load_balancing_scheme = "EXTERNAL_MANAGED"
  port_range            = "443"
  target                = google_compute_target_https_proxy.blazor.id
  ip_address            = google_compute_global_address.blazor.id
}

# IAP で認証されたユーザー（Identity Platform 経由含む）がアクセス可能
resource "google_iap_web_backend_service_iam_member" "users" {
  project             = var.project_id
  web_backend_service = google_compute_backend_service.blazor.name
  role                = "roles/iap.httpsResourceAccessor"
  member              = var.iap_accessor_member
}

# IAP API のサービスエージェントを明示作成（未作成だと invoker 付与後も Cloud Run が 403 になる）
resource "google_project_service_identity" "iap" {
  provider = google-beta
  project  = var.project_id
  service  = "iap.googleapis.com"
}

# Serverless NEG → Cloud Run 呼び出し
resource "google_cloud_run_v2_service_iam_member" "serverless_neg" {
  project  = var.project_id
  location = var.region
  name     = var.cloud_run_service_name
  role     = "roles/run.invoker"
  member   = "serviceAccount:service-${data.google_project.this.number}@serverless-robot-prod.iam.gserviceaccount.com"
}

# IAP サービスエージェント → Cloud Run（LB+IAP 通過後の呼び出し元）
resource "google_cloud_run_v2_service_iam_member" "iap_sa" {
  project  = var.project_id
  location = var.region
  name     = var.cloud_run_service_name
  role     = "roles/run.invoker"
  member   = "serviceAccount:${google_project_service_identity.iap.email}"

  depends_on = [google_project_service_identity.iap]
}

# Identity Platform（外部 ID）を IAP に紐付け。login_page_uri が空のときは作らない。
resource "google_iap_settings" "blazor_gcip" {
  count = var.gcip_login_page_uri != "" ? 1 : 0

  name = "projects/${data.google_project.this.number}/iap_web/compute/services/${google_compute_backend_service.blazor.generated_id}"

  access_settings {
    gcip_settings {
      tenant_ids     = var.gcip_tenant_ids
      login_page_uri = var.gcip_login_page_uri
    }
  }

  depends_on = [google_compute_backend_service.blazor]
}
