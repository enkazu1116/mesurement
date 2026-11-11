locals {
  app_label = "measurement-app"

  canary_image = var.canary_image != "" ? var.canary_image : var.image
  blue_image   = var.blue_image != "" ? var.blue_image : var.image
  green_image  = var.green_image != "" ? var.green_image : var.image

  workloads = var.release_strategy == "rolling" ? {
    rolling = {
      name     = "measurement-app"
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
      name     = "measurement-app-stable"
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
      name     = "measurement-app-canary"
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
      name     = "measurement-app-blue"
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
      name     = "measurement-app-green"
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
        service_account_name = kubernetes_service_account.app.metadata[0].name

        container {
          name  = "app"
          image = each.value.image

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
            value = "service.namespace=measurement,deployment.environment=gke,release.strategy=${var.release_strategy}"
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

          liveness_probe {
            http_get {
              path = "/health"
              port = 8080
            }
            initial_delay_seconds = 30
            period_seconds        = 20
          }
        }
      }
    }
  }
}

resource "kubernetes_pod_disruption_budget_v1" "app" {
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

resource "kubernetes_service" "app" {
  metadata {
    name      = "measurement-app"
    namespace = var.namespace
    labels = {
      app              = local.app_label
      release_strategy = var.release_strategy
    }
  }

  spec {
    type                    = "LoadBalancer"
    session_affinity        = "ClientIP"
    external_traffic_policy = "Cluster"
    selector                = local.service_selector

    port {
      port        = 80
      target_port = 8080
    }
  }
}
