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
