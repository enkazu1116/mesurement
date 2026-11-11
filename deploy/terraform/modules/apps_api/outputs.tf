output "service_name" {
  value = kubernetes_service.api.metadata[0].name
}

output "service_account_name" {
  value = kubernetes_service_account.api.metadata[0].name
}

output "release_strategy" {
  value = var.release_strategy
}

output "active_slot" {
  value = var.release_strategy == "blue_green" ? var.active_slot : null
}

output "deployment_names" {
  value = [for w in local.workloads : w.name]
}
