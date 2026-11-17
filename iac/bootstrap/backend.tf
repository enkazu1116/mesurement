# CMEK = Cloud KMS で作った顧客管理鍵を GCS に紐づけること。
# 順序: API有効化 → KeyRing/Key → GCS SA へ鍵権限 → バケット(encryption)

data "google_project" "current" {
  project_id = var.project_id
}

locals {
  # GCS が CMEK でオブジェクトを加復号するために使うサービスエージェント
  gcs_service_agent = "serviceAccount:service-${data.google_project.current.number}@gs-project-accounts.iam.gserviceaccount.com"
}

resource "google_project_service" "apis" {
  for_each = toset([
    "cloudkms.googleapis.com",
    "storage.googleapis.com",
    "iam.googleapis.com",
  ])

  project            = var.project_id
  service            = each.value
  disable_on_destroy = false
}

# --- CMEK 用の Cloud KMS ---

resource "google_kms_key_ring" "tfstate" {
  name     = "measurement-tfstate"
  location = var.region
  project  = var.project_id

  depends_on = [google_project_service.apis]
}

resource "google_kms_crypto_key" "tfstate" {
  name            = "measurement-tfstate"
  key_ring        = google_kms_key_ring.tfstate.id
  purpose         = "ENCRYPT_DECRYPT"
  rotation_period = "7776000s" # 90日

  version_template {
    algorithm        = "GOOGLE_SYMMETRIC_ENCRYPTION"
    protection_level = "SOFTWARE"
  }

  # 誤削除で state が復号不能になるのを防ぐ
  lifecycle {
    prevent_destroy = true
  }
}

# GCS サービスエージェントに鍵の使用を許可（これがないと CMEK バケット作成に失敗する）
resource "google_kms_crypto_key_iam_member" "gcs_encrypter_decrypter" {
  crypto_key_id = google_kms_crypto_key.tfstate.id
  role          = "roles/cloudkms.cryptoKeyEncrypterDecrypter"
  member        = local.gcs_service_agent
}

# --- tfstate バケット（CMEK） ---

resource "google_storage_bucket" "tfstate" {
  name     = "measurement-tfstate"
  location = var.region
  project  = var.project_id

  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"

  versioning {
    enabled = true
  }

  # 90日超の非現行バージョンを削除（live state は対象外）
  lifecycle_rule {
    condition {
      age        = 90
      with_state = "ARCHIVED"
    }
    action {
      type = "Delete"
    }
  }

  encryption {
    default_kms_key_name = google_kms_crypto_key.tfstate.id
  }

  labels = {
    environment = var.environment
    team        = var.team
    purpose     = "tfstate"
  }

  depends_on = [
    google_kms_crypto_key_iam_member.gcs_encrypter_decrypter,
  ]
}

# --- バケット IAM ---

resource "google_storage_bucket_iam_member" "viewer" {
  bucket = google_storage_bucket.tfstate.name
  role   = "roles/storage.objectViewer"
  member = "group:mesurement-viewers@favoreng.com"
}

resource "google_storage_bucket_iam_member" "editors" {
  bucket = google_storage_bucket.tfstate.name
  role   = "roles/storage.objectUser"
  member = "group:mesurement-editors@favoreng.com"
}

resource "google_storage_bucket_iam_member" "admin" {
  bucket = google_storage_bucket.tfstate.name
  role   = "roles/storage.objectAdmin"
  member = "group:mesurement-admins@favoreng.com"
}
