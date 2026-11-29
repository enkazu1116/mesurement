output "connection_name" {
  value       = google_sql_database_instance.mesurement_db_instance.connection_name
  description = "Cloud SQL 接続名（PROJECT:REGION:INSTANCE）。Cloud Run Auth Proxy / Unix socket 用"
}

output "instance_name" {
  value       = google_sql_database_instance.mesurement_db_instance.name
  description = "Cloud SQL インスタンス名"
}

output "database_name" {
  value       = google_sql_database.main.name
  description = "データベース名"
}

output "admin_user_name" {
  value       = google_sql_user.admin_user.name
  description = "admin ユーザー名"
}

output "member_user_name" {
  value       = google_sql_user.member_user.name
  description = "member ユーザー名"
}

output "admin_password_secret_id" {
  value       = google_secret_manager_secret.admin_password.secret_id
  description = "admin パスワードの Secret Manager secret_id"
  # Cloud Run が latest を参照する前に version が存在することを保証
  depends_on = [google_secret_manager_secret_version.admin_password]
}

output "member_password_secret_id" {
  value       = google_secret_manager_secret.member_password.secret_id
  description = "member パスワードの Secret Manager secret_id"
  depends_on  = [google_secret_manager_secret_version.member_password]
}

output "unix_socket_path" {
  value       = "/cloudsql/${google_sql_database_instance.mesurement_db_instance.connection_name}"
  description = "Cloud Run 上の Unix socket パス（Postgres host に指定）"
}

output "connection_string_secret_id" {
  value       = google_secret_manager_secret.connection_string.secret_id
  description = "Npgsql 接続文字列（Unix socket）の Secret Manager secret_id"
  depends_on  = [google_secret_manager_secret_version.connection_string]
}
