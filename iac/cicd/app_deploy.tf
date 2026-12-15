locals {
  app_deploy_sa_id = "mesurement-app-deploy"
  app_path_filters = [
    "MeasurementSystemAPI_Ver1.0.5.1/**",
    "MeasurementApp_BlazorServer/**",
    "iac/cloudbuild/app-*.yaml",
    "iac/cloudbuild/scripts/**",
  ]
}

# アプリ build / push / Cloud Run 更新用 SA
resource "google_service_account" "app_deploy" {
  project      = var.project_id
  account_id   = local.app_deploy_sa_id
  display_name = "App Deploy (Cloud Build)"
  description  = "Builds images, pushes to Artifact Registry, updates Cloud Run"

  depends_on = [google_project_service.apis]
}

resource "google_service_account_iam_member" "app_deploy_self_user" {
  service_account_id = google_service_account.app_deploy.name
  role               = "roles/iam.serviceAccountUser"
  member             = "serviceAccount:${google_service_account.app_deploy.email}"
}

resource "google_service_account_iam_member" "cloudbuild_act_as_app_deploy" {
  service_account_id = google_service_account.app_deploy.name
  role               = "roles/iam.serviceAccountUser"
  member             = "serviceAccount:service-${data.google_project.this.number}@gcp-sa-cloudbuild.iam.gserviceaccount.com"

  depends_on = [google_project_service.apis]
}

locals {
  app_deploy_project_roles = toset([
    "roles/run.developer",
    "roles/artifactregistry.writer",
    "roles/logging.logWriter",
    "roles/viewer",
  ])
}

resource "google_project_iam_member" "app_deploy" {
  for_each = local.app_deploy_project_roles

  project = var.project_id
  role    = each.value
  member  = "serviceAccount:${google_service_account.app_deploy.email}"
}

# Cloud Run 更新時にランタイム SA を触る場合に備える
resource "google_project_iam_member" "app_deploy_sa_user" {
  project = var.project_id
  role    = "roles/iam.serviceAccountUser"
  member  = "serviceAccount:${google_service_account.app_deploy.email}"
}

# PR → テスト + イメージビルド（デプロイなし）
resource "google_cloudbuild_trigger" "app_ci" {
  project     = var.project_id
  location    = var.region
  name        = "app-ci"
  description = "PR against main with app/** → test + docker build"

  repository_event_config {
    repository = google_cloudbuildv2_repository.github.id
    pull_request {
      branch = "^main$"
    }
  }

  included_files = local.app_path_filters
  filename       = "iac/cloudbuild/app-ci.yaml"

  service_account = google_service_account.app_deploy.id

  substitutions = {
    _ENVIRONMENT = "dev"
    _REGION      = var.region
  }

  depends_on = [
    google_project_iam_member.app_deploy,
    google_service_account_iam_member.cloudbuild_act_as_app_deploy,
  ]
}

# main push → build / push / Cloud Run update (dev)
resource "google_cloudbuild_trigger" "app_deploy_dev" {
  project     = var.project_id
  location    = var.region
  name        = "app-deploy-dev"
  description = "Push to main with app/** → deploy API+Blazor to Cloud Run (dev)"

  repository_event_config {
    repository = google_cloudbuildv2_repository.github.id
    push {
      branch = "^main$"
    }
  }

  included_files = local.app_path_filters
  filename       = "iac/cloudbuild/app-deploy.yaml"

  service_account = google_service_account.app_deploy.id

  substitutions = {
    _ENVIRONMENT = "dev"
    _REGION      = var.region
  }

  depends_on = [
    google_project_iam_member.app_deploy,
    google_service_account_iam_member.cloudbuild_act_as_app_deploy,
  ]
}

# 手動 + 承認 → deploy (prod)
resource "google_cloudbuild_trigger" "app_deploy_prod" {
  project     = var.project_id
  location    = var.region
  name        = "app-deploy-prod"
  description = "Manual + approval → deploy API+Blazor to Cloud Run (prod)"

  source_to_build {
    repository = google_cloudbuildv2_repository.github.id
    ref        = "refs/heads/main"
    repo_type  = "GITHUB"
  }

  git_file_source {
    path       = "iac/cloudbuild/app-deploy.yaml"
    repository = google_cloudbuildv2_repository.github.id
    revision   = "refs/heads/main"
    repo_type  = "GITHUB"
  }

  service_account = google_service_account.app_deploy.id

  approval_config {
    approval_required = true
  }

  substitutions = {
    _ENVIRONMENT = "prod"
    _REGION      = var.region
  }

  depends_on = [
    google_project_iam_member.app_deploy,
    google_service_account_iam_member.cloudbuild_act_as_app_deploy,
  ]
}
