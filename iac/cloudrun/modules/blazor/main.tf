locals {
  otel_sidecar         = var.enable_otel_sidecar && var.otel_collector_config != ""
  otel_collector_image = "us-docker.pkg.dev/cloud-ops-agents-artifacts/google-cloud-opentelemetry-collector/otelcol-google:0.165.2-r.1"

  env_vars = merge(
    {
      GOOGLE_CLOUD_PROJECT   = var.project_id
      ASPNETCORE_URLS        = "http://+:${var.container_port}"
      ASPNETCORE_ENVIRONMENT = var.aspnetcore_environment
      Hosting__Https         = "false"
      # カスタムドメイン直下配信時は path_base=""（Hosting__PathBase 空）
      Hosting__PathBase        = var.path_base
      Api__BaseUrl             = var.api_base_url
      OTEL_SERVICE_NAME        = var.otel_service_name
      OTEL_RESOURCE_ATTRIBUTES = var.otel_resource_attributes
    },
    local.otel_sidecar ? {
      OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
      OTEL_EXPORTER_OTLP_PROTOCOL = "grpc"
    } : {},
    var.env_vars,
  )
}

# OTel Collector の設定（API と同じ内容）。Secret をボリュームとしてサイドカーに渡す
resource "google_secret_manager_secret" "otel_collector" {
  count = local.otel_sidecar ? 1 : 0

  secret_id = "${var.name}-otel-collector-config"
  project   = var.project_id

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "otel_collector" {
  count = local.otel_sidecar ? 1 : 0

  secret      = google_secret_manager_secret.otel_collector[0].id
  secret_data = var.otel_collector_config
}

resource "google_secret_manager_secret_iam_member" "otel_collector_accessor" {
  count = local.otel_sidecar ? 1 : 0

  project   = var.project_id
  secret_id = google_secret_manager_secret.otel_collector[0].secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${var.service_account_email}"
}

# Blazor Server 向け Cloud Run（v2）
# SignalR 回路のため session_affinity / CPU 常時割当 / 長めの timeout を既定にする
resource "google_cloud_run_v2_service" "this" {
  name     = var.name
  location = var.region
  project  = var.project_id
  ingress  = var.ingress

  # 開発時の destroy を容易にする（本番では true 推奨）
  deletion_protection = false

  template {
    service_account                  = var.service_account_email
    session_affinity                 = true
    timeout                          = var.timeout
    max_instance_request_concurrency = var.concurrency
    execution_environment            = "EXECUTION_ENVIRONMENT_GEN2"

    scaling {
      min_instance_count = var.min_instances
      max_instance_count = var.max_instances
    }

    containers {
      name       = "blazor"
      image      = var.image
      depends_on = local.otel_sidecar ? ["collector"] : null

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

      resources {
        limits = {
          cpu    = var.cpu
          memory = var.memory
        }
        # WebSocket / SignalR 中も CPU を確保する
        cpu_idle          = false
        startup_cpu_boost = true
      }

      startup_probe {
        http_get {
          path = var.health_path
          port = var.container_port
        }
        initial_delay_seconds = 5
        period_seconds        = 5
        failure_threshold     = 12
      }

      liveness_probe {
        http_get {
          path = var.health_path
          port = var.container_port
        }
        period_seconds = 20
      }
    }

    # Google-Built OTel Collector（API と同じ構成）
    dynamic "containers" {
      for_each = local.otel_sidecar ? [1] : []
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
      for_each = local.otel_sidecar ? [1] : []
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
