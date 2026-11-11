locals {
  app_label = "measurement-api"

  canary_image = var.canary_image != "" ? var.canary_image : var.image
  blue_image   = var.blue_image != "" ? var.blue_image : var.image
  green_image  = var.green_image != "" ? var.green_image : var.image

  workloads = var.release_strategy == "rolling" ? {
    rolling = {
      name     = "measurement-api"
      image    = var.image
      replicas = var.replicas
      labels = {
        app   = local.app_label
        track = "stable"
      }
      match_labels = {
        app = local.app_label
      }
    }
    } : var.release_strategy == "canary" ? {
    stable = {
      name     = "measurement-api-stable"
      image    = var.image
      replicas = var.stable_replicas
      labels = {
        app   = local.app_label
        track = "stable"
      }
      match_labels = {
        app   = local.app_label
        track = "stable"
      }
    }
    canary = {
      name     = "measurement-api-canary"
      image    = local.canary_image
      replicas = var.canary_replicas
      labels = {
        app   = local.app_label
        track = "canary"
      }
      match_labels = {
        app   = local.app_label
        track = "canary"
      }
    }
    } : {
    blue = {
      name     = "measurement-api-blue"
      image    = local.blue_image
      replicas = var.active_slot == "blue" ? var.replicas : var.idle_replicas
      labels = {
        app  = local.app_label
        slot = "blue"
      }
      match_labels = {
        app  = local.app_label
        slot = "blue"
      }
    }
    green = {
      name     = "measurement-api-green"
      image    = local.green_image
      replicas = var.active_slot == "green" ? var.replicas : var.idle_replicas
      labels = {
        app  = local.app_label
        slot = "green"
      }
      match_labels = {
        app  = local.app_label
        slot = "green"
      }
    }
  }

  service_selector = var.release_strategy == "blue_green" ? {
    app  = local.app_label
    slot = var.active_slot
    } : {
    app = local.app_label
  }
}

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
  for_each = local.workloads

  metadata {
    name      = each.value.name
    namespace = var.namespace
    labels    = each.value.labels
  }

  spec {
    replicas = each.value.replicas

    strategy {
      type = "RollingUpdate"
      rolling_update {
        max_unavailable = "0"
        max_surge       = "1"
      }
    }

    selector {
      match_labels = each.value.match_labels
    }

    template {
      metadata {
        labels = each.value.labels
      }

      spec {
        service_account_name = kubernetes_service_account.api.metadata[0].name

        container {
          name  = "api"
          image = each.value.image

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
            value = "service.namespace=measurement,deployment.environment=gke,release.strategy=${var.release_strategy}"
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

          liveness_probe {
            http_get {
              path = "/health"
              port = 8080
            }
            initial_delay_seconds = 30
            period_seconds        = 20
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

resource "kubernetes_pod_disruption_budget_v1" "api" {
  for_each = { for k, v in local.workloads : k => v if v.replicas > 1 }

  metadata {
    name      = "${each.value.name}-pdb"
    namespace = var.namespace
  }

  spec {
    min_available = 1
    selector {
      match_labels = each.value.match_labels
    }
  }
}

resource "kubernetes_service" "api" {
  metadata {
    name      = "measurement-api"
    namespace = var.namespace
    labels = {
      app              = local.app_label
      release_strategy = var.release_strategy
    }
  }

  spec {
    selector = local.service_selector

    port {
      port        = 80
      target_port = 8080
    }
  }
}
