output "namespace" {
  value = module.namespace.name
}

output "otel_endpoint" {
  value = local.otel_endpoint
}

output "api_platform" {
  value = var.api_platform
}

output "api_base_url" {
  value = local.api_base
}

output "api_service_name" {
  value = try(module.api[0].service_name, null)
}

output "web_service_name" {
  value = module.web.service_name
}

output "release_strategy" {
  value = var.release_strategy
}

output "active_slot" {
  value = try(module.api[0].active_slot, module.web.active_slot)
}

output "api_deployments" {
  value = try(module.api[0].deployment_names, [])
}

output "web_deployments" {
  value = module.web.deployment_names
}
