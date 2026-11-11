data "google_project" "current" {
  project_id = var.project_id
}

locals {
  name = "measurement"

  # Cost vs durability profiles for Cloud SQL.
  sql_profiles = {
    dev = {
      tier              = "db-f1-micro"
      availability_type = "ZONAL"
      activation_policy = "NEVER"
      backup_enabled    = false
      pitr_enabled      = false
      backup_retained   = 3
      disk_size_gb      = 10
      disk_autoresize   = false
    }
    staging = {
      tier              = "db-f1-micro"
      availability_type = "ZONAL"
      activation_policy = "ALWAYS"
      backup_enabled    = true
      pitr_enabled      = false
      backup_retained   = 7
      disk_size_gb      = 20
      disk_autoresize   = true
    }
    prod = {
      tier              = "db-custom-1-3840"
      availability_type = "REGIONAL"
      activation_policy = "ALWAYS"
      backup_enabled    = true
      pitr_enabled      = true
      backup_retained   = 14
      disk_size_gb      = 50
      disk_autoresize   = true
    }
  }

  sql = local.sql_profiles[var.environment]

  services = toset([
    "compute.googleapis.com",
    "container.googleapis.com",
    "sqladmin.googleapis.com",
    "servicenetworking.googleapis.com",
    "artifactregistry.googleapis.com",
    "cloudbuild.googleapis.com",
    "iam.googleapis.com",
    "logging.googleapis.com",
    "monitoring.googleapis.com",
    "cloudtrace.googleapis.com",
    "clouderrorreporting.googleapis.com",
    "cloudbilling.googleapis.com",
    "billingbudgets.googleapis.com",
    "run.googleapis.com",
    "vpcaccess.googleapis.com",
  ])
}

resource "random_password" "db" {
  length  = 24
  special = false
}

resource "random_password" "jwt" {
  length  = 48
  special = false
}

module "apis" {
  source   = "../modules/project_apis"
  services = local.services
}

module "network" {
  source = "../modules/network"
  name   = local.name
  region = var.region

  depends_on = [module.apis]
}

module "registry" {
  source         = "../modules/registry"
  project_id     = var.project_id
  project_number = data.google_project.current.number
  region         = var.region

  depends_on = [module.apis]
}

module "cloudsql" {
  source            = "../modules/cloudsql"
  region            = var.region
  network_id        = module.network.network_id
  database_password = random_password.db.result

  tier                  = local.sql.tier
  availability_type     = local.sql.availability_type
  activation_policy     = local.sql.activation_policy
  backup_enabled        = local.sql.backup_enabled
  pitr_enabled          = local.sql.pitr_enabled
  backup_retained_count = local.sql.backup_retained
  disk_size_gb          = local.sql.disk_size_gb
  disk_autoresize       = local.sql.disk_autoresize

  depends_on = [module.network]
}

module "gke" {
  source              = "../modules/gke"
  name                = local.name
  region              = var.region
  network_id          = module.network.network_id
  subnet_id           = module.network.subnet_id
  pods_range_name     = module.network.pods_range_name
  services_range_name = module.network.services_range_name

  depends_on = [module.apis, module.network]
}

module "identities" {
  source     = "../modules/identities"
  project_id = var.project_id
  namespace  = local.name

  depends_on = [module.gke]
}
