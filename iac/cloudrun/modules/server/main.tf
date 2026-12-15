# Cloud Trace用に必要な情報をモジュールに渡す
locals {
  otel_collector_image = "us-docker.pkg.dev/cloud-ops-agents-artifacts/google-cloud-opentelemetry-collector/otelcol-google:0.165.2-r.1"
  env_vars = merge(
    {
      GOOGLE_CLOUD_PROJECT = var.project_id
    },
    var.enable_otel_sidecar ? {
      OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
      OTEL_EXPORTER_OTLP_PROTOCOL = "grpc"
    } : {},
    var.env_vars,
  )
}

resource "google_secret_manager_secret" "otel_collector" {
  count = var.enable_otel_sidecar ? 1 : 0

  secret_id = "${var.name}-otel-collector-config"
  project   = var.project_id

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "otel_collector" {
  count = var.enable_otel_sidecar ? 1 : 0

  secret      = google_secret_manager_secret.otel_collector[0].id
  secret_data = file("${path.module}/otel_collector_config.yaml")
}

resource "google_secret_manager_secret_iam_member" "otel_collector_accessor" {
  count = var.enable_otel_sidecar ? 1 : 0

  project   = var.project_id
  secret_id = google_secret_manager_secret.otel_collector[0].secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${var.service_account_email}"
}

# 公開 API 向け Cloud Run サービス（v2）
# Cloud SQL は volumes.cloud_sql_instance で Auth Proxy（Unix socket）接続
# 任意で Google-Built OTel Collector サイドカーを同居させる
resource "google_cloud_run_v2_service" "this" {
  name     = var.name
  location = var.region
  project  = var.project_id

  # 開発時の destroy を容易にする（本番では true 推奨）
  deletion_protection = false

  template {
    service_account = var.service_account_email

    # リクエスト単位のレイテンシ等を Cloud Trace に寄せやすくする
    execution_environment = "EXECUTION_ENVIRONMENT_GEN2"

    # Cloud SQL Private IP 到達用 Direct VPC egress
    dynamic "vpc_access" {
      for_each = var.vpc_network != "" && var.vpc_subnetwork != "" ? [1] : []
      content {
        egress = var.vpc_egress
        network_interfaces {
          network    = var.vpc_network
          subnetwork = var.vpc_subnetwork
        }
      }
    }

    containers {
      name       = "api"
      image      = var.image
      depends_on = var.enable_otel_sidecar ? ["collector"] : null

      ports {
        container_port = var.container_port
      }

      dynamic "env" {
        for_each = local.env_vars
        content {
          name  = env.key
          value = env.value
        }
      }

      dynamic "env" {
        for_each = var.secret_env_vars
        content {
          name = env.key
          value_source {
            secret_key_ref {
              secret  = env.value.secret
              version = env.value.version
            }
          }
        }
      }

      # リソースは最低限で様子見。負荷テストで不足なら調整する
      resources {
        limits = {
          cpu    = var.cpu
          memory = var.memory
        }
      }

      dynamic "volume_mounts" {
        for_each = length(var.cloud_sql_instances) > 0 ? [1] : []
        content {
          name       = "cloudsql"
          mount_path = "/cloudsql"
        }
      }
    }

    dynamic "containers" {
      for_each = var.enable_otel_sidecar ? [1] : []
      content {
        name  = "collector"
        image = local.otel_collector_image
        args  = ["--config=/etc/otelcol-google/config.yaml"]

        resources {
          cpu_idle = false
          limits = {
            cpu    = var.collector_cpu
            memory = var.collector_memory
          }
        }

        env {
          name  = "GOOGLE_CLOUD_PROJECT"
          value = var.project_id
        }

        volume_mounts {
          name       = "otel-config"
          mount_path = "/etc/otelcol-google"
        }

        startup_probe {
          http_get {
            path = "/"
            port = 13133
          }
          timeout_seconds   = 30
          period_seconds    = 10
          failure_threshold = 12
        }

        liveness_probe {
          http_get {
            path = "/"
            port = 13133
          }
          timeout_seconds = 30
          period_seconds  = 30
        }
      }
    }

    dynamic "volumes" {
      for_each = length(var.cloud_sql_instances) > 0 ? [1] : []
      content {
        name = "cloudsql"
        cloud_sql_instance {
          instances = var.cloud_sql_instances
        }
      }
    }

    dynamic "volumes" {
      for_each = var.enable_otel_sidecar ? [1] : []
      content {
        name = "otel-config"
        secret {
          secret       = google_secret_manager_secret.otel_collector[0].secret_id
          default_mode = 292 # 0444
          items {
            path    = "config.yaml"
            version = "latest"
          }
        }
      }
    }
  }

  # 最初は100%のトラフィック
  # 次バージョンに段階的移行をする場合にトラフィックを分割
  traffic {
    percent = 100
    type    = "TRAFFIC_TARGET_ALLOCATION_TYPE_LATEST"
  }

  # トラフィック配分は Cloud Build のカナリア（iac/cloudbuild/scripts/canary-deploy.sh）が管理する。
  # ロールバックで旧リビジョンに固定した後、apply で LATEST（失敗したリビジョン）へ戻さないよう無視する。
  lifecycle {
    ignore_changes = [traffic]
  }

  depends_on = [
    google_secret_manager_secret_version.otel_collector,
    google_secret_manager_secret_iam_member.otel_collector_accessor,
  ]
}

resource "google_cloud_run_v2_service_iam_member" "public_access" {
  count = var.allow_unauthenticated ? 1 : 0

  project  = var.project_id
  location = google_cloud_run_v2_service.this.location
  name     = google_cloud_run_v2_service.this.name
  role     = "roles/run.invoker"
  member   = "allUsers"
}
