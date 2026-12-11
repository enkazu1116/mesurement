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


output "admin_password_secret_id" {
  value       = google_secret_manager_secret.admin_password.secret_id
  description = "admin パスワードの Secret Manager secret_id"
  # Cloud Run が latest を参照する前に version が存在することを保証
  depends_on = [google_secret_manager_secret_version.admin_password]
}

output "iam_user_names" {
  value       = { for k, u in google_sql_user.iam_service_accounts : k => u.name }
  description = "IAM DB ユーザー名（論理名 → Postgres ロール名）。接続文字列の Username に使う"
}

output "private_ip_address" {
  value       = google_sql_database_instance.mesurement_db_instance.private_ip_address
  description = "Cloud SQL の Private IP（Direct VPC egress から直接接続する）"
}
