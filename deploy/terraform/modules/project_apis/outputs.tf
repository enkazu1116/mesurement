output "services" {
  value = { for k, v in google_project_service.services : k => v.service }
}
