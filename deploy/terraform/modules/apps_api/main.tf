resource "kubernetes_service_account" "api" {
  metadata {
    name      = "measurement-api"
    namespace = var.namespace
    annotations = {
      "iam.gke.io/gcp-service-account" = var.gcp_service_account
    }
  }
}

resource "kubernetes_secret" "api" {
  metadata {
    name      = "measurement-api"
    namespace = var.namespace
  }

  data = {
    ConnectionStrings__DefaultConnection = var.db_url
    AppSettings__Secret                  = var.jwt_secret
  }
}

resource "kubernetes_deployment" "api" {
  metadata {
    name      = "measurement-api"
    namespace = var.namespace
    labels = {
      app = "measurement-api"
    }
  }

  spec {
    replicas = 1

    selector {
      match_labels = {
        app = "measurement-api"
      }
    }

    template {
      metadata {
        labels = {
          app = "measurement-api"
        }
      }

      spec {
        service_account_name = kubernetes_service_account.api.metadata[0].name

        container {
          name  = "api"
          image = var.image

          port {
            container_port = 8080
          }

          env_from {
            secret_ref {
              name = kubernetes_secret.api.metadata[0].name
            }
          }

          env {
            name  = "OTEL_SERVICE_NAME"
            value = "measurement-api"
          }

          env {
            name  = "OTEL_EXPORTER_OTLP_ENDPOINT"
            value = var.otel_endpoint
          }

          env {
            name  = "OTEL_EXPORTER_OTLP_PROTOCOL"
            value = "grpc"
          }

          env {
            name  = "OTEL_RESOURCE_ATTRIBUTES"
            value = "service.namespace=measurement,deployment.environment=gke"
          }

          resources {
            requests = {
              cpu                 = "250m"
              memory              = "512Mi"
              "ephemeral-storage" = "1Gi"
            }
          }

          readiness_probe {
            http_get {
              path = "/health"
              port = 8080
            }
            initial_delay_seconds = 10
            period_seconds        = 10
          }
        }

        container {
          name  = "cloud-sql-proxy"
          image = "gcr.io/cloud-sql-connectors/cloud-sql-proxy:2.15.2"
          args = [
            "--private-ip",
            "--port=5432",
            "--structured-logs",
            var.sql_connection_name,
          ]

          security_context {
            run_as_non_root = true
          }

          resources {
            requests = {
              cpu                 = "50m"
              memory              = "128Mi"
              "ephemeral-storage" = "100Mi"
            }
          }
        }
      }
    }
  }
}

resource "kubernetes_service" "api" {
  metadata {
    name      = "measurement-api"
    namespace = var.namespace
  }

  spec {
    selector = {
      app = "measurement-api"
    }

    port {
      port        = 80
      target_port = 8080
    }
  }
}
