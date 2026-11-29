locals {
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
    var.env_vars,
  )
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
      name  = "blazor"
      image = var.image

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
  }

  traffic {
    percent = 100
    type    = "TRAFFIC_TARGET_ALLOCATION_TYPE_LATEST"
  }
}

resource "google_cloud_run_v2_service_iam_member" "public_access" {
  count = var.allow_unauthenticated ? 1 : 0

  project  = var.project_id
  location = google_cloud_run_v2_service.this.location
  name     = google_cloud_run_v2_service.this.name
  role     = "roles/run.invoker"
  member   = "allUsers"
}
