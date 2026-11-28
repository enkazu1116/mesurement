output "email_password_enabled" {
  value       = var.enable_email_password
  description = "Email/Password が有効か"
}

output "saml_provider_names" {
  value       = [for p in var.saml_providers : p.name]
  description = "登録した SAML IdP 名"
}

output "oidc_provider_names" {
  value       = [for p in var.oidc_providers : p.name]
  description = "登録した OIDC IdP 名"
}
