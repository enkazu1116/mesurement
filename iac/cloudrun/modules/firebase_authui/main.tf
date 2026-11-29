/**
 * 公開ログイン UI 用 Firebase Hosting サイト。
 * 静的ファイルのデプロイは authui/ から firebase deploy で行う。
 */

resource "google_project_service" "firebase" {
  for_each = toset([
    "firebase.googleapis.com",
    "firebasehosting.googleapis.com",
  ])

  project            = var.project_id
  service            = each.value
  disable_on_destroy = false
}

resource "google_firebase_project" "default" {
  provider = google-beta
  project  = var.project_id

  depends_on = [google_project_service.firebase]
}

resource "google_firebase_hosting_site" "authui" {
  provider = google-beta
  project  = var.project_id
  site_id  = var.site_id

  depends_on = [google_firebase_project.default]
}

# 独自ドメイン（空ならスキップ。DNS 検証は Console / CLI 側でも可）
resource "google_firebase_hosting_custom_domain" "authui" {
  count = var.custom_domain != "" ? 1 : 0

  provider      = google-beta
  project       = var.project_id
  site_id       = google_firebase_hosting_site.authui.site_id
  custom_domain = var.custom_domain

  wait_dns_verification = false
}
