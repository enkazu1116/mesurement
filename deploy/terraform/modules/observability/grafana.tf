resource "kubernetes_service_account" "grafana" {
  metadata {
    name      = "measurement-grafana"
    namespace = var.namespace
    annotations = {
      "iam.gke.io/gcp-service-account" = google_service_account.grafana.email
    }
  }
}

resource "kubernetes_secret" "grafana" {
  metadata {
    name      = "measurement-grafana"
    namespace = var.namespace
  }

  data = {
    admin-user     = "admin"
    admin-password = random_password.grafana.result
  }
}

resource "kubernetes_config_map" "grafana_datasources" {
  metadata {
    name      = "grafana-datasources"
    namespace = var.namespace
  }

  data = {
    "datasources.yaml" = <<-EOT
      apiVersion: 1
      datasources:
        - name: Google Cloud Monitoring
          type: stackdriver
          access: proxy
          isDefault: true
          jsonData:
            authenticationType: gce
            defaultProject: ${var.project_id}
        - name: Google Cloud Logging
          type: googlecloud-logging-datasource
          access: proxy
          jsonData:
            authenticationType: gce
            defaultProject: ${var.project_id}
        - name: Google Cloud Trace
          type: googlecloud-trace-datasource
          access: proxy
          jsonData:
            authenticationType: gce
            defaultProject: ${var.project_id}
    EOT
  }
}

resource "kubernetes_config_map" "grafana_dashboards_provider" {
  metadata {
    name      = "grafana-dashboards-provider"
    namespace = var.namespace
  }

  data = {
    "dashboards.yaml" = <<-EOT
      apiVersion: 1
      providers:
        - name: measurement
          orgId: 1
          folder: Measurement
          type: file
          disableDeletion: false
          updateIntervalSeconds: 30
          options:
            path: /var/lib/grafana/dashboards
    EOT
  }
}

resource "kubernetes_config_map" "grafana_dashboard" {
  metadata {
    name      = "grafana-dashboard-measurement"
    namespace = var.namespace
  }

  data = {
    "measurement-overview.json" = jsonencode({
      annotations          = { list = [] }
      editable             = true
      fiscalYearStartMonth = 0
      graphTooltip         = 1
      id                   = null
      links                = []
      panels = [
        {
          title   = "How to explore"
          type    = "text"
          gridPos = { h = 6, w = 24, x = 0, y = 0 }
          options = {
            mode    = "markdown"
            content = <<-MD
              ## Measurement System observability

              - **Google Cloud Monitoring** (default): GKE system metrics and Managed Prometheus metrics from the OTel collector.
              - **Google Cloud Logging**: filter `resource.labels.namespace_name="${var.namespace}"`.
              - **Google Cloud Trace**: look for services `measurement-api` and `measurement-app`.

              Cloud Console dashboard ID is also exported from Terraform (`monitoring_dashboard_id`).
            MD
          }
        },
        {
          title   = "Cloud Monitoring — open Explore"
          type    = "text"
          gridPos = { h = 4, w = 24, x = 0, y = 6 }
          options = {
            mode    = "markdown"
            content = "Use Explore → Google Cloud Monitoring with MQL/PromQL, e.g. `kubernetes.io/container/cpu/request_utilization` filtered by cluster `${var.cluster_name}`."
          }
        }
      ]
      schemaVersion = 39
      tags          = ["measurement", "gke"]
      templating    = { list = [] }
      time          = { from = "now-1h", to = "now" }
      timezone      = "browser"
      title         = "Measurement System Overview"
      uid           = "measurement-overview"
      version       = 1
    })
  }
}

resource "kubernetes_deployment" "grafana" {
  metadata {
    name      = "grafana"
    namespace = var.namespace
    labels = {
      app = "grafana"
    }
  }

  spec {
    replicas = 1

    selector {
      match_labels = {
        app = "grafana"
      }
    }

    template {
      metadata {
        labels = {
          app = "grafana"
        }
      }

      spec {
        service_account_name = kubernetes_service_account.grafana.metadata[0].name

        container {
          name  = "grafana"
          image = "grafana/grafana-oss:11.5.2"

          port {
            container_port = 3000
          }

          env {
            name = "GF_SECURITY_ADMIN_USER"
            value_from {
              secret_key_ref {
                name = kubernetes_secret.grafana.metadata[0].name
                key  = "admin-user"
              }
            }
          }

          env {
            name = "GF_SECURITY_ADMIN_PASSWORD"
            value_from {
              secret_key_ref {
                name = kubernetes_secret.grafana.metadata[0].name
                key  = "admin-password"
              }
            }
          }

          env {
            name  = "GF_INSTALL_PLUGINS"
            value = "googlecloud-logging-datasource,googlecloud-trace-datasource"
          }

          env {
            name  = "GF_PATHS_PROVISIONING"
            value = "/etc/grafana/provisioning"
          }

          env {
            name  = "GF_USERS_ALLOW_SIGN_UP"
            value = "false"
          }

          env {
            name  = "GF_AUTH_ANONYMOUS_ENABLED"
            value = "false"
          }

          volume_mount {
            name       = "datasources"
            mount_path = "/etc/grafana/provisioning/datasources"
            read_only  = true
          }

          volume_mount {
            name       = "dashboards-provider"
            mount_path = "/etc/grafana/provisioning/dashboards"
            read_only  = true
          }

          volume_mount {
            name       = "dashboards"
            mount_path = "/var/lib/grafana/dashboards"
            read_only  = true
          }

          resources {
            requests = {
              cpu                 = "100m"
              memory              = "256Mi"
              "ephemeral-storage" = "512Mi"
            }
          }

          readiness_probe {
            http_get {
              path = "/api/health"
              port = 3000
            }
            initial_delay_seconds = 15
            period_seconds        = 10
          }
        }

        volume {
          name = "datasources"
          config_map {
            name = kubernetes_config_map.grafana_datasources.metadata[0].name
          }
        }

        volume {
          name = "dashboards-provider"
          config_map {
            name = kubernetes_config_map.grafana_dashboards_provider.metadata[0].name
          }
        }

        volume {
          name = "dashboards"
          config_map {
            name = kubernetes_config_map.grafana_dashboard.metadata[0].name
          }
        }
      }
    }
  }
}

resource "kubernetes_service" "grafana" {
  metadata {
    name      = "grafana"
    namespace = var.namespace
  }

  spec {
    type = "LoadBalancer"
    selector = {
      app = "grafana"
    }

    port {
      port        = 80
      target_port = 3000
    }
  }
}
