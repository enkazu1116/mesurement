provider "google" {
  project = var.project_id
  region  = var.region

  # 課金・参照先をプロジェクトに固定
  user_project_override = true
  billing_project       = var.project_id
}
