# Cloud Trace用に必要な情報をモジュールに渡す
locals {
  env_vars = merge(
    {
      GOOGLE_CLOUD_PROJECT = var.project_id
    },
    var.env_vars,
  )
}

# 公開 API 向け Cloud Run サービス（v2）
# Cloud SQL は volumes.cloud_sql_instance で Auth Proxy（Unix socket）接続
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

    containers {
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

    dynamic "volumes" {
      for_each = length(var.cloud_sql_instances) > 0 ? [1] : []
      content {
        name = "cloudsql"
        cloud_sql_instance {
          instances = var.cloud_sql_instances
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
}

resource "google_cloud_run_v2_service_iam_member" "public_access" {
  count = var.allow_unauthenticated ? 1 : 0

  project  = var.project_id
  location = google_cloud_run_v2_service.this.location
  name     = google_cloud_run_v2_service.this.name
  role     = "roles/run.invoker"
  member   = "allUsers"
}
