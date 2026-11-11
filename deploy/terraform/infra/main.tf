data "google_project" "current" {
  project_id = var.project_id
}

locals {
  name = "measurement"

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
