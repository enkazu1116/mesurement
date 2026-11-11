output "connection_name" {
  value = google_sql_database_instance.postgres.connection_name
}

output "instance_name" {
  value = google_sql_database_instance.postgres.name
}

output "database_name" {
  value = google_sql_database.app.name
}

output "database_user" {
  value = google_sql_user.app.name
}

output "backup_enabled" {
  value = var.backup_enabled
}

output "activation_policy" {
  value = var.activation_policy
}
