resource "kubernetes_service_account" "otel" {
  metadata {
    name      = "measurement-otel"
    namespace = var.namespace
    annotations = {
      "iam.gke.io/gcp-service-account" = google_service_account.otel.email
    }
  }
}

resource "kubernetes_config_map" "otel" {
  metadata {
    name      = "otel-collector-config"
    namespace = var.namespace
  }

  data = {
    "config.yaml" = <<-EOT
      receivers:
        otlp:
          protocols:
            grpc:
              endpoint: 0.0.0.0:4317
            http:
              endpoint: 0.0.0.0:4318

      processors:
        batch:
          timeout: 5s
          send_batch_size: 256
        resourcedetection:
          detectors: [env, gcp]
          timeout: 5s

      exporters:
        googlecloud:
          project: ${var.project_id}
          log:
            default_log_name: measurement-otel
        googlemanagedprometheus:
          project: ${var.project_id}

      extensions:
        health_check:
          endpoint: 0.0.0.0:13133

      service:
        extensions: [health_check]
        pipelines:
          traces:
            receivers: [otlp]
            processors: [resourcedetection, batch]
            exporters: [googlecloud]
          metrics:
            receivers: [otlp]
            processors: [resourcedetection, batch]
            exporters: [googlemanagedprometheus]
          logs:
            receivers: [otlp]
            processors: [resourcedetection, batch]
            exporters: [googlecloud]
    EOT
  }
}

resource "kubernetes_deployment" "otel" {
  metadata {
    name      = "otel-collector"
    namespace = var.namespace
    labels = {
      app = "otel-collector"
    }
  }

  spec {
    replicas = 1

    selector {
      match_labels = {
        app = "otel-collector"
      }
    }

    template {
      metadata {
        labels = {
          app = "otel-collector"
        }
      }

      spec {
        service_account_name = kubernetes_service_account.otel.metadata[0].name

        container {
          name  = "otel-collector"
          image = "otel/opentelemetry-collector-contrib:0.120.0"
          args  = ["--config=/conf/config.yaml"]

          port {
            name           = "otlp-grpc"
            container_port = 4317
          }

          port {
            name           = "otlp-http"
            container_port = 4318
          }

          port {
            name           = "health"
            container_port = 13133
          }

          volume_mount {
            name       = "config"
            mount_path = "/conf"
            read_only  = true
          }

          resources {
            requests = {
              cpu                 = "100m"
              memory              = "256Mi"
              "ephemeral-storage" = "256Mi"
            }
          }

          readiness_probe {
            http_get {
              path = "/"
              port = 13133
            }
            initial_delay_seconds = 5
            period_seconds        = 10
          }

          liveness_probe {
            http_get {
              path = "/"
              port = 13133
            }
            initial_delay_seconds = 15
            period_seconds        = 20
          }
        }

        volume {
          name = "config"
          config_map {
            name = kubernetes_config_map.otel.metadata[0].name
            items {
              key  = "config.yaml"
              path = "config.yaml"
            }
          }
        }
      }
    }
  }
}

resource "kubernetes_service" "otel" {
  metadata {
    name      = "otel-collector"
    namespace = var.namespace
  }

  spec {
    selector = {
      app = "otel-collector"
    }

    port {
      name        = "otlp-grpc"
      port        = 4317
      target_port = 4317
    }

    port {
      name        = "otlp-http"
      port        = 4318
      target_port = 4318
    }
  }
}
