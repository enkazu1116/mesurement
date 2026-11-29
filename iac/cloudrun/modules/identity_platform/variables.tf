variable "project_id" {
  type        = string
  description = "GCP project ID"
}

variable "enable_email_password" {
  type        = bool
  default     = true
  description = "Email/Password サインインを有効化"
}

variable "enable_google_idp" {
  type        = bool
  default     = false
  description = "Google IdP を有効化（client_id/secret 必須）"
}

variable "google_idp_client_id" {
  type        = string
  default     = ""
  description = "Google IdP OAuth client ID"
}

variable "google_idp_client_secret" {
  type        = string
  default     = ""
  sensitive   = true
  description = "Google IdP OAuth client secret"
}

variable "saml_providers" {
  type = list(object({
    name             = string
    display_name     = string
    idp_entity_id    = string
    sso_url          = string
    sp_entity_id     = string
    callback_uri     = string
    idp_certificates = list(string)
    sign_request     = optional(bool, true)
  }))
  default     = []
  description = "任意の SAML IdP 設定"
}

variable "oidc_providers" {
  type = list(object({
    name          = string
    display_name  = string
    client_id     = string
    client_secret = string
    issuer        = string
  }))
  default     = []
  description = "任意の OIDC IdP 設定"
}

variable "authorized_domains" {
  type        = list(string)
  default     = []
  description = "Identity Platform 認可ドメイン（空なら Terraform で上書きしない）"
}
