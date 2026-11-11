locals {
  infra     = data.terraform_remote_state.infra.outputs
  namespace = local.infra.namespace
  # Deterministic in-cluster DNS; collector is created by the observability stack.
  otel_endpoint = "http://otel-collector.${local.namespace}.svc.cluster.local:4317"
  db_url        = "Host=127.0.0.1;Port=5432;Database=mss_db;Username=measurement;Password=${local.infra.db_password}"

  gke_api_base = "http://measurement-api.${local.namespace}.svc.cluster.local/api/"
  api_base     = var.api_platform == "cloudrun" ? data.terraform_remote_state.cloudrun[0].outputs.api_base_url : local.gke_api_base
}

module "namespace" {
  source = "../modules/apps_namespace"
  name   = local.namespace
}

module "api" {
  count  = var.api_platform == "gke" ? 1 : 0
  source = "../modules/apps_api"

  namespace           = module.namespace.name
  image               = local.infra.api_image
  gcp_service_account = local.infra.api_service_account
  db_url              = local.db_url
  jwt_secret          = local.infra.jwt_secret
  sql_connection_name = local.infra.sql_connection_name
  otel_endpoint       = local.otel_endpoint

  release_strategy = var.release_strategy
  replicas         = var.replicas
  stable_replicas  = var.stable_replicas
  canary_replicas  = var.canary_replicas
  canary_image     = var.api_canary_image
  active_slot      = var.active_slot
  blue_image       = var.api_blue_image
  green_image      = var.api_green_image
  idle_replicas    = var.idle_replicas
}

module "web" {
  source              = "../modules/apps_web"
  namespace           = module.namespace.name
  image               = local.infra.app_image
  gcp_service_account = local.infra.app_service_account
  api_base_url        = local.api_base
  otel_endpoint       = local.otel_endpoint

  release_strategy = var.release_strategy
  replicas         = var.replicas
  stable_replicas  = var.stable_replicas
  canary_replicas  = var.canary_replicas
  canary_image     = var.app_canary_image
  active_slot      = var.active_slot
  blue_image       = var.app_blue_image
  green_image      = var.app_green_image
  idle_replicas    = var.idle_replicas
}
