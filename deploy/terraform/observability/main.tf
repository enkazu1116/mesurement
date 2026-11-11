locals {
  infra = data.terraform_remote_state.infra.outputs
  apps  = data.terraform_remote_state.apps.outputs
}

module "observability" {
  source = "../modules/observability"

  project_id                = local.infra.project_id
  namespace                 = local.apps.namespace
  cluster_name              = local.infra.cluster_name
  api_service_account_email = local.infra.api_service_account
  app_service_account_email = local.infra.app_service_account
}
