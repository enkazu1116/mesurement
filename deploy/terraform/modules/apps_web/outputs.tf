output "service_name" {
  value = kubernetes_service.app.metadata[0].name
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
