locals {
  tfstate_bucket = var.tfstate_bucket != "" ? var.tfstate_bucket : "${var.project_id}-tfstate"
  ci_sa_id       = "mesurement-tf-ci"
}

resource "google_project_service" "apis" {
  for_each = toset([
    "cloudbuild.googleapis.com",
    "cloudresourcemanager.googleapis.com",
    "iam.googleapis.com",
    "secretmanager.googleapis.com",
    "serviceusage.googleapis.com",
  ])

  project            = var.project_id
  service            = each.value
  disable_on_destroy = false
}

resource "google_service_account" "tf_ci" {
  project      = var.project_id
  account_id   = local.ci_sa_id
  display_name = "Terraform CI (Cloud Build)"
  description  = "Runs terraform plan/apply for iac/cloudrun via Cloud Build"

  depends_on = [google_project_service.apis]
}

# Cloud Build がユーザー指定 SA で実行するために必要
resource "google_service_account_iam_member" "tf_ci_self_user" {
  service_account_id = google_service_account.tf_ci.name
  role               = "roles/iam.serviceAccountUser"
  member             = "serviceAccount:${google_service_account.tf_ci.email}"
}

data "google_project" "this" {
  project_id = var.project_id
}

# Cloud Build サービスエージェントがカスタム SA を使えるようにする
resource "google_service_account_iam_member" "cloudbuild_act_as" {
  service_account_id = google_service_account.tf_ci.name
  role               = "roles/iam.serviceAccountUser"
  member             = "serviceAccount:service-${data.google_project.this.number}@gcp-sa-cloudbuild.iam.gserviceaccount.com"

  depends_on = [google_project_service.apis]
}

# Terraform が触る範囲向けロール（不足は初回 apply で追加）
locals {
  tf_ci_project_roles = toset([
    "roles/run.admin",
    "roles/cloudsql.admin",
    "roles/storage.admin",
    "roles/iam.serviceAccountAdmin",
    "roles/iam.serviceAccountUser",
    "roles/secretmanager.admin",
    "roles/compute.networkAdmin",
    "roles/compute.admin",
    "roles/monitoring.admin",
    "roles/logging.admin",
    "roles/artifactregistry.admin",
    "roles/servicenetworking.networksAdmin",
    "roles/iap.admin",
    "roles/identitytoolkit.admin",
    "roles/firebaseauth.admin",
    "roles/serviceusage.serviceUsageAdmin",
    "roles/resourcemanager.projectIamAdmin",
    "roles/cloudkms.admin",
    "roles/cloudbuild.builds.editor",
    "roles/viewer",
  ])
}

resource "google_project_iam_member" "tf_ci" {
  for_each = local.tf_ci_project_roles

  project = var.project_id
  role    = each.value
  member  = "serviceAccount:${google_service_account.tf_ci.email}"
}

resource "google_project_iam_member" "tf_ci_log_writer" {
  project = var.project_id
  role    = "roles/logging.logWriter"
  member  = "serviceAccount:${google_service_account.tf_ci.email}"
}

resource "google_storage_bucket_iam_member" "tfstate_object_admin" {
  bucket = local.tfstate_bucket
  role   = "roles/storage.objectAdmin"
  member = "serviceAccount:${google_service_account.tf_ci.email}"
}

resource "google_kms_crypto_key_iam_member" "tfstate_encrypter_decrypter" {
  count = var.tfstate_kms_key_id != "" ? 1 : 0

  crypto_key_id = var.tfstate_kms_key_id
  role          = "roles/cloudkms.cryptoKeyEncrypterDecrypter"
  member        = "serviceAccount:${google_service_account.tf_ci.email}"
}

# --- Secret Manager（値は手動でバージョン追加）---

resource "google_secret_manager_secret" "alert_email" {
  count = var.create_alert_email_secret ? 1 : 0

  project   = var.project_id
  secret_id = "tf-ci-alert-email"

  replication {
    auto {}
  }

  depends_on = [google_project_service.apis]
}

resource "google_secret_manager_secret_iam_member" "alert_email_accessor" {
  count = var.create_alert_email_secret ? 1 : 0

  project   = var.project_id
  secret_id = google_secret_manager_secret.alert_email[0].secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${google_service_account.tf_ci.email}"
}

resource "google_secret_manager_secret" "iap_oauth_client_secret" {
  count = var.create_iap_oauth_secret ? 1 : 0

  project   = var.project_id
  secret_id = "tf-ci-iap-oauth-client-secret"

  replication {
    auto {}
  }

  depends_on = [google_project_service.apis]
}

resource "google_secret_manager_secret_iam_member" "iap_oauth_accessor" {
  count = var.create_iap_oauth_secret ? 1 : 0

  project   = var.project_id
  secret_id = google_secret_manager_secret.iap_oauth_client_secret[0].secret_id
  role      = "roles/secretmanager.secretAccessor"
  member    = "serviceAccount:${google_service_account.tf_ci.email}"
}

# --- GitHub リポジトリ（接続はコンソールで作成済み前提）---

resource "google_cloudbuildv2_repository" "github" {
  project           = var.project_id
  location          = var.region
  name              = var.github_repo
  parent_connection = var.repository_connection
  remote_uri        = "https://github.com/${var.github_owner}/${var.github_repo}.git"

  depends_on = [google_project_service.apis]
}

# PR → terraform plan（dev state）
resource "google_cloudbuild_trigger" "tf_plan" {
  project     = var.project_id
  location    = var.region
  name        = "iac-tf-plan"
  description = "PR against main with iac/** → terraform plan (dev)"

  repository_event_config {
    repository = google_cloudbuildv2_repository.github.id
    pull_request {
      branch = "^main$"
    }
  }

  included_files = ["iac/**"]
  filename       = "iac/cloudbuild/tf-plan.yaml"

  service_account = google_service_account.tf_ci.id

  substitutions = {
    _ENVIRONMENT     = "dev"
    _TFSTATE_BUCKET  = local.tfstate_bucket
    _TF_DIR          = "iac/cloudrun"
  }

  depends_on = [
    google_project_iam_member.tf_ci,
    google_service_account_iam_member.cloudbuild_act_as,
  ]
}

# main push → terraform apply (dev)
resource "google_cloudbuild_trigger" "tf_apply_dev" {
  project     = var.project_id
  location    = var.region
  name        = "iac-tf-apply-dev"
  description = "Push to main with iac/** → terraform apply (dev)"

  repository_event_config {
    repository = google_cloudbuildv2_repository.github.id
    push {
      branch = "^main$"
    }
  }

  included_files = ["iac/**"]
  filename       = "iac/cloudbuild/tf-apply.yaml"

  service_account = google_service_account.tf_ci.id

  substitutions = {
    _ENVIRONMENT    = "dev"
    _TFSTATE_BUCKET = local.tfstate_bucket
    _TF_DIR         = "iac/cloudrun"
  }

  depends_on = [
    google_project_iam_member.tf_ci,
    google_service_account_iam_member.cloudbuild_act_as,
  ]
}

# 手動 + 承認必須 → terraform apply (prod)
resource "google_cloudbuild_trigger" "tf_apply_prod" {
  project     = var.project_id
  location    = var.region
  name        = "iac-tf-apply-prod"
  description = "Manual + approval → terraform apply (prod)"

  source_to_build {
    repository = google_cloudbuildv2_repository.github.id
    ref        = "refs/heads/main"
    repo_type  = "GITHUB"
  }

  git_file_source {
    path       = "iac/cloudbuild/tf-apply.yaml"
    repository = google_cloudbuildv2_repository.github.id
    revision   = "refs/heads/main"
    repo_type  = "GITHUB"
  }

  service_account = google_service_account.tf_ci.id

  approval_config {
    approval_required = true
  }

  substitutions = {
    _ENVIRONMENT    = "prod"
    _TFSTATE_BUCKET = local.tfstate_bucket
    _TF_DIR         = "iac/cloudrun"
  }

  depends_on = [
    google_project_iam_member.tf_ci,
    google_service_account_iam_member.cloudbuild_act_as,
  ]
}
