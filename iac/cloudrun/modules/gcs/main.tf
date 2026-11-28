# アプリケーション用 GCS バケット（画像・PDF 等）
resource "google_storage_bucket" "this" {
  name     = var.name
  project  = var.project_id
  location = var.location

  uniform_bucket_level_access = true
  public_access_prevention    = "enforced"
  force_destroy               = var.force_destroy

  versioning {
    enabled = true
  }

  # 非現行バージョンを一定期間後に削除（現行オブジェクトは対象外）
  lifecycle_rule {
    condition {
      age        = var.noncurrent_version_days
      with_state = "ARCHIVED"
    }
    action {
      type = "Delete"
    }
  }

  labels = {
    environment = var.environment
    purpose     = var.purpose
    managed_by  = "terraform"
  }
}

# Cloud Run ランタイム SA にオブジェクト読み書きを付与
resource "google_storage_bucket_iam_member" "runtime_object_admin" {
  bucket = google_storage_bucket.this.name
  role   = "roles/storage.objectAdmin"
  member = "serviceAccount:${var.runtime_service_account_email}"
}
