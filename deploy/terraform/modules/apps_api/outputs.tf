output "service_name" {
  value = kubernetes_service.api.metadata[0].name
}

output "service_account_name" {
  value = kubernetes_service_account.api.metadata[0].name
}
