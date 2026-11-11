resource "kubernetes_service_account" "app" {
  metadata {
    name      = "measurement-app"
    namespace = var.namespace
    annotations = {
      "iam.gke.io/gcp-service-account" = var.gcp_service_account
    }
  }
}

resource "kubernetes_deployment" "app" {
  metadata {
    name      = "measurement-app"
    namespace = var.namespace
    labels = {
      app = "measurement-app"
    }
  }

  spec {
    replicas = 1

    selector {
      match_labels = {
        app = "measurement-app"
      }
    }

    template {
      metadata {
        labels = {
          app = "measurement-app"
        }
      }

      spec {
        service_account_name = kubernetes_service_account.app.metadata[0].name

        container {
          name  = "app"
          image = var.image

          port {
            container_port = 8080
          }

          env {
            name  = "Api__BaseUrl"
            value = var.api_base_url
          }

          env {
            name  = "OTEL_SERVICE_NAME"
            value = "measurement-app"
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
              cpu                 = "500m"
              memory              = "2Gi"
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
      }
    }
  }
}

resource "kubernetes_service" "app" {
  metadata {
    name      = "measurement-app"
    namespace = var.namespace
  }

  spec {
    type                    = "LoadBalancer"
    session_affinity        = "ClientIP"
    external_traffic_policy = "Cluster"
    selector = {
      app = "measurement-app"
    }

    port {
      port        = 80
      target_port = 8080
    }
  }
}
