locals {
  infra     = data.terraform_remote_state.infra.outputs
  namespace = local.infra.namespace
  # Deterministic in-cluster DNS; collector is created by the observability stack.
  otel_endpoint = "http://otel-collector.${local.namespace}.svc.cluster.local:4317"
  db_url        = "Host=127.0.0.1;Port=5432;Database=mss_db;Username=measurement;Password=${local.infra.db_password}"
  api_base      = "http://measurement-api.${local.namespace}.svc.cluster.local/api/"
}

module "namespace" {
  source = "../modules/apps_namespace"
  name   = local.namespace
}

module "api" {
  source              = "../modules/apps_api"
  namespace           = module.namespace.name
  image               = local.infra.api_image
  gcp_service_account = local.infra.api_service_account
  db_url              = local.db_url
  jwt_secret          = local.infra.jwt_secret
  sql_connection_name = local.infra.sql_connection_name
  otel_endpoint       = local.otel_endpoint
}

module "web" {
  source              = "../modules/apps_web"
  namespace           = module.namespace.name
  image               = local.infra.app_image
  gcp_service_account = local.infra.app_service_account
  api_base_url        = local.api_base
  otel_endpoint       = local.otel_endpoint
}
