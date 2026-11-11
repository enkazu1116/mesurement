locals {
  infra     = data.terraform_remote_state.infra.outputs
  namespace = "measurement"
  api_image = local.infra.api_image
  app_image = local.infra.app_image
  sql_conn  = local.infra.sql_connection_name
  db_url    = "Host=127.0.0.1;Port=5432;Database=mss_db;Username=measurement;Password=${local.infra.db_password}"
  api_base  = "http://measurement-api.${local.namespace}.svc.cluster.local/api/"
}

resource "kubernetes_namespace" "measurement" {
  metadata {
    name = local.namespace
  }
}

resource "kubernetes_service_account" "api" {
  metadata {
    name      = "measurement-api"
    namespace = kubernetes_namespace.measurement.metadata[0].name
    annotations = {
      "iam.gke.io/gcp-service-account" = local.infra.api_service_account
    }
  }
}

resource "kubernetes_service_account" "app" {
  metadata {
    name      = "measurement-app"
    namespace = kubernetes_namespace.measurement.metadata[0].name
    annotations = {
      "iam.gke.io/gcp-service-account" = local.infra.app_service_account
    }
  }
}

resource "kubernetes_secret" "api" {
  metadata {
    name      = "measurement-api"
    namespace = kubernetes_namespace.measurement.metadata[0].name
  }

  data = {
    ConnectionStrings__DefaultConnection = local.db_url
    AppSettings__Secret                  = local.infra.jwt_secret
  }
}

resource "kubernetes_deployment" "api" {
  metadata {
    name      = "measurement-api"
    namespace = kubernetes_namespace.measurement.metadata[0].name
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
          image = local.api_image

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
            value = local.otel_endpoint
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
            local.sql_conn,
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
    namespace = kubernetes_namespace.measurement.metadata[0].name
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

resource "kubernetes_deployment" "app" {
  metadata {
    name      = "measurement-app"
    namespace = kubernetes_namespace.measurement.metadata[0].name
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
          image = local.app_image

          port {
            container_port = 8080
          }

          env {
            name  = "Api__BaseUrl"
            value = local.api_base
          }

          env {
            name  = "OTEL_SERVICE_NAME"
            value = "measurement-app"
          }

          env {
            name  = "OTEL_EXPORTER_OTLP_ENDPOINT"
            value = local.otel_endpoint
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
    namespace = kubernetes_namespace.measurement.metadata[0].name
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
