locals {
  infra = data.terraform_remote_state.infra.outputs
}

module "api" {
  source = "../modules/cloudrun_api"

  project_id            = local.infra.project_id
  region                = local.infra.region
  image                 = local.infra.api_image
  service_account_email = local.infra.api_service_account
  sql_connection_name   = local.infra.sql_connection_name
  db_password           = local.infra.db_password
  jwt_secret            = local.infra.jwt_secret
  network_name          = local.infra.network_name
  subnet_name           = local.infra.subnet_name

  allow_unauthenticated = var.allow_unauthenticated
  min_instances         = var.min_instances
  max_instances         = var.max_instances
  ingress               = var.ingress
}
