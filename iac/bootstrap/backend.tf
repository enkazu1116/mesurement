# CMEK = Cloud KMS で作った顧客管理鍵を GCS に紐づけること。
# 順序: API有効化 → GCS SA 取得/作成 → KeyRing/Key → GCS SA へ鍵権限 → バケット(encryption)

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

# プロジェクト番号から手組みすると、初回は SA 未作成で 400 になる。
# この data source が GCS サービスエージェントを取得（なければ作成）する。
data "google_storage_project_service_account" "gcs" {
  project = var.project_id

  depends_on = [google_project_service.apis]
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
  member        = "serviceAccount:${data.google_storage_project_service_account.gcs.email_address}"
}

# --- tfstate バケット（CMEK） ---

resource "google_storage_bucket" "tfstate" {
  # GCS バケット名はグローバル一意。プロジェクト ID を含めて衝突を避ける。
  name     = "${var.project_id}-tfstate"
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

# バケット IAM（グループ）は後回し。
# mesurement-*-@favoreng.com が未作成のため、ここで付与すると 400 になる。
# プロジェクト Owner / 実行ユーザーの権限で tfstate は読み書きできる。
# グループ作成後に viewer / editor / admin の iam_member を追加すればよい。
