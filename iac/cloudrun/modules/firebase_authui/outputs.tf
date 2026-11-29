output "site_id" {
  value       = google_firebase_hosting_site.authui.site_id
  description = "Firebase Hosting site ID"
}

output "default_url" {
  value       = "https://${google_firebase_hosting_site.authui.site_id}.web.app/"
  description = "Default Firebase Hosting URL"
}

output "custom_domain" {
  value       = var.custom_domain
  description = "Custom domain (empty if unset)"
}

output "login_page_uri_hint" {
  value       = var.custom_domain != "" ? "https://${var.custom_domain}/" : "https://${google_firebase_hosting_site.authui.site_id}.web.app/"
  description = "Suggested GCIP_LOGIN_PAGE_URI"
}
