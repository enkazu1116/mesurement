/**
 * Identity Platform（GCIP）の有効化。
 * Email/Password を標準で有効にし、SAML/OIDC は variables で任意追加。
 */
resource "google_identity_platform_config" "default" {
  project = var.project_id

  sign_in {
    allow_duplicate_emails = false

    email {
      enabled           = var.enable_email_password
      password_required = true
    }
  }

  # Firebase Hosting / アプリ独自ドメインを含める（空なら API 既定のまま）
  authorized_domains = length(var.authorized_domains) > 0 ? var.authorized_domains : null
}

# Google IdP（会社 Google アカウント等）。有効時のみ。
resource "google_identity_platform_default_supported_idp_config" "google" {
  count = var.enable_google_idp ? 1 : 0

  project       = var.project_id
  enabled       = true
  idp_id        = "google.com"
  client_id     = var.google_idp_client_id
  client_secret = var.google_idp_client_secret

  depends_on = [google_identity_platform_config.default]
}

# 外部 SAML IdP（任意）
resource "google_identity_platform_inbound_saml_config" "saml" {
  for_each = { for p in var.saml_providers : p.name => p }

  project      = var.project_id
  name         = each.value.name
  display_name = each.value.display_name
  enabled      = true

  idp_config {
    idp_entity_id = each.value.idp_entity_id
    sso_url       = each.value.sso_url
    sign_request  = lookup(each.value, "sign_request", true)

    dynamic "idp_certificates" {
      for_each = each.value.idp_certificates
      content {
        x509_certificate = idp_certificates.value
      }
    }
  }

  sp_config {
    sp_entity_id = each.value.sp_entity_id
    callback_uri = each.value.callback_uri
  }

  depends_on = [google_identity_platform_config.default]
}

# 外部 OIDC IdP（任意）
resource "google_identity_platform_oauth_idp_config" "oidc" {
  for_each = { for p in var.oidc_providers : p.name => p }

  project       = var.project_id
  name          = each.value.name
  display_name  = each.value.display_name
  enabled       = true
  client_id     = each.value.client_id
  issuer        = each.value.issuer
  client_secret = each.value.client_secret

  depends_on = [google_identity_platform_config.default]
}
