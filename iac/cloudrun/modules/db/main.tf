resource "google_sql_database_instance" "mesurement_db_instance" {
  project             = var.project_id
  name                = var.instance_name
  database_version    = "POSTGRES_16"
  region              = var.region
  deletion_protection = var.deletion_protection

  # 最小構成で開発向け
  # 本番環境は、データ量を測定して適切な構成に変更
  settings {
    tier = var.tier
    # 明示的にEnterprise Editionを指定
    edition           = "ENTERPRISE"
    availability_type = "ZONAL"
    disk_size         = 10
    disk_type         = "PD_SSD"

    ip_configuration {
      # Private IP のみ（Public IP なし）。Cloud Run は Auth Proxy + Direct VPC で到達
      ipv4_enabled                                  = false
      private_network                               = var.private_network_id
      enable_private_path_for_google_cloud_services = true
    }

    # IAM データベース認証（Cloud Run / Migrator の SA がパスワードなしで接続する）
    database_flags {
      name  = "cloudsql.iam_authentication"
      value = "on"
    }

    # PITR は WAL を保持して任意時点へ復元できるようにする（backup 有効時のみ）
    backup_configuration {
      enabled                        = var.backup_enabled
      point_in_time_recovery_enabled = var.backup_enabled
      transaction_log_retention_days = var.backup_enabled ? var.transaction_log_retention_days : null
      start_time                     = "17:00"

      dynamic "backup_retention_settings" {
        for_each = var.backup_enabled ? [1] : []
        content {
          retained_backups = var.retained_backups
          retention_unit   = "COUNT"
        }
      }
    }
  }
}

resource "google_sql_database" "main" {
  project  = var.project_id
  name     = var.database_name
  instance = google_sql_database_instance.mesurement_db_instance.name
}

# --- admin は緊急用（break-glass）。パスワードは random 生成 → Secret Manager に保存 ---

resource "random_password" "admin" {
  length           = 32
  special          = true
  override_special = "!#$%&*()-_=+[]{}<>:?"
}


resource "google_secret_manager_secret" "admin_password" {
  project   = var.project_id
  secret_id = "${var.instance_name}-admin-password"

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "admin_password" {
  secret      = google_secret_manager_secret.admin_password.id
  secret_data = random_password.admin.result
}



resource "google_sql_user" "admin_user" {
  project  = var.project_id
  name     = "admin"
  password = random_password.admin.result
  instance = google_sql_database_instance.mesurement_db_instance.name
}


# --- IAM データベースユーザー（パスワードなし）---
# 名前は SA メールから ".gserviceaccount.com" を除いたもの（Cloud SQL の仕様）。
# 権限（GRANT）は Terraform ではなく Migrator ジョブが冪等に付与する。
resource "google_sql_user" "iam_service_accounts" {
  for_each = var.iam_service_account_emails

  project  = var.project_id
  name     = trimsuffix(each.value, ".gserviceaccount.com")
  instance = google_sql_database_instance.mesurement_db_instance.name
  type     = "CLOUD_IAM_SERVICE_ACCOUNT"
}
