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

    backup_configuration {
      enabled                        = var.backup_enabled
      point_in_time_recovery_enabled = var.backup_enabled
      start_time                     = "17:00"
    }
  }
}

resource "google_sql_database" "main" {
  project  = var.project_id
  name     = var.database_name
  instance = google_sql_database_instance.mesurement_db_instance.name
}

# --- パスワードは random 生成 → Secret Manager に保存（tf コードに平文を書かない）---

resource "random_password" "admin" {
  length           = 32
  special          = true
  override_special = "!#$%&*()-_=+[]{}<>:?"
}

resource "random_password" "member" {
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

resource "google_secret_manager_secret" "member_password" {
  project   = var.project_id
  secret_id = "${var.instance_name}-member-password"

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "member_password" {
  secret      = google_secret_manager_secret.member_password.id
  secret_data = random_password.member.result
}

resource "google_sql_user" "admin_user" {
  project  = var.project_id
  name     = "admin"
  password = random_password.admin.result
  instance = google_sql_database_instance.mesurement_db_instance.name
}

resource "google_sql_user" "member_user" {
  project  = var.project_id
  name     = "member"
  password = random_password.member.result
  instance = google_sql_database_instance.mesurement_db_instance.name
}

# Cloud Run / ASP.NET Core: ConnectionStrings__DefaultConnection 用
# Host は Auth Proxy の Unix socket（/cloudsql/PROJECT:REGION:INSTANCE）
resource "google_secret_manager_secret" "connection_string" {
  project   = var.project_id
  secret_id = "${var.instance_name}-connection-string"

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "connection_string" {
  secret = google_secret_manager_secret.connection_string.id
  secret_data = join(";", [
    "Host=/cloudsql/${google_sql_database_instance.mesurement_db_instance.connection_name}",
    "Username=${google_sql_user.admin_user.name}",
    "Password=${random_password.admin.result}",
    "Database=${google_sql_database.main.name}",
  ])
}
