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
  sql_instance_name         = try(local.infra.sql_instance_name, "")

  alert_email           = var.alert_email
  alert_webhook_url     = var.alert_webhook_url
  uptime_check_host     = var.uptime_check_host
  billing_account_id    = var.billing_account_id
  monthly_budget_amount = var.monthly_budget_amount
  budget_currency       = var.budget_currency
}
