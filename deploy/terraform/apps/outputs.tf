output "namespace" {
  value = module.namespace.name
}

output "otel_endpoint" {
  value = local.otel_endpoint
}

output "api_service_name" {
  value = module.api.service_name
}

output "web_service_name" {
  value = module.web.service_name
}

output "release_strategy" {
  value = var.release_strategy
}

output "active_slot" {
  value = module.api.active_slot
}

output "api_deployments" {
  value = module.api.deployment_names
}

output "web_deployments" {
  value = module.web.deployment_names
}
