# スキーマ移行ジョブ（EF Core Migrations）
# Cloud Build（iac/cloudbuild/app-deploy.yaml）が、アプリをデプロイする前に
#   gcloud run jobs update ... --image=<migrator>:<SHA> && gcloud run jobs execute ... --wait
# で実行する。失敗したらデプロイは行わない。
#
# 接続は Cloud SQL IAM データベース認証（Migrator SA のトークン）。
# 初回のみ必要な「Migrator ロールへの public スキーマ権限付与」は admin（緊急用パスワード）で行う。

# admin パスワード（ブートストラップ用）は Migrator SA だけが読める
resource "google_secret_manager_secret_iam_member" "migrator_admin_password" {
  project   = var.project_id
  secret_id = module.db.admin_password_secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${google_service_account.migrator.email}"
}

resource "google_cloud_run_v2_job" "migrate" {
  count = var.deploy_cloud_run ? 1 : 0

  name     = local.migrate_job_name
  location = var.region
  project  = var.project_id

  deletion_protection = false

  template {
    # 1 回の実行で 1 タスク。スキーマ移行は並列実行しない
    task_count  = 1
    parallelism = 1

    template {
      service_account = google_service_account.migrator.email
      max_retries     = 0
      timeout         = "900s"

      # Cloud SQL Private IP 到達用 Direct VPC egress
      vpc_access {
        egress = "PRIVATE_RANGES_ONLY"
        network_interfaces {
          network    = module.network.network_name
          subnetwork = module.network.subnet_name
        }
      }

      containers {
        # 初回作成時のイメージ。以降は Cloud Build が SHA タグで更新する
        image = local.migrator_image

        env {
          name  = "Database__UseIamAuth"
          value = "true"
        }
        env {
          name  = "Database__Host"
          value = module.db.private_ip_address
        }
        env {
          name  = "Database__Name"
          value = module.db.database_name
        }
        env {
          name  = "Database__User"
          value = module.db.iam_user_names["migrator"]
        }
        # DML 権限を付与するアプリ用ロール（カンマ区切り）
        env {
          name  = "Grants__AppRoles"
          value = module.db.iam_user_names["api"]
        }
        env {
          name  = "Bootstrap__AdminUser"
          value = module.db.admin_user_name
        }
        env {
          name = "Bootstrap__AdminPassword"
          value_source {
            secret_key_ref {
              secret  = module.db.admin_password_secret_id
              version = "latest"
            }
          }
        }

        resources {
          limits = {
            cpu    = "1"
            memory = "512Mi"
          }
        }
      }
    }
  }

  lifecycle {
    # イメージは Cloud Build が更新するため Terraform では追従しない
    ignore_changes = [template[0].template[0].containers[0].image]
  }

  depends_on = [
    module.db,
    module.network,
    google_project_iam_member.migrator_roles,
    google_project_iam_member.cloudrun_network_user,
    google_secret_manager_secret_iam_member.migrator_admin_password,
  ]
}
