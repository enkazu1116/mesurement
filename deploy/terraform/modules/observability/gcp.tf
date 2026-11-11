resource "random_password" "grafana" {
  length  = 24
  special = false
}

resource "google_service_account" "otel" {
  account_id   = "measurement-otel"
  display_name = "OpenTelemetry collector → Cloud Trace / Logging / Metrics"
}

resource "google_service_account" "grafana" {
  account_id   = "measurement-grafana"
  display_name = "Grafana → Cloud Monitoring / Logging / Trace"
}

locals {
  observability_writers = {
    api  = var.api_service_account_email
    app  = var.app_service_account_email
    otel = google_service_account.otel.email
  }

  writer_roles = toset([
    "roles/cloudtrace.agent",
    "roles/logging.logWriter",
    "roles/monitoring.metricWriter",
  ])

  grafana_roles = toset([
    "roles/monitoring.viewer",
    "roles/logging.viewer",
    "roles/cloudtrace.user",
  ])
}

resource "google_project_iam_member" "observability_writers" {
  for_each = {
    for pair in setproduct(keys(local.observability_writers), local.writer_roles) :
    "${pair[0]}-${replace(pair[1], "/", "_")}" => {
      member = "serviceAccount:${local.observability_writers[pair[0]]}"
      role   = pair[1]
    }
  }

  project = var.project_id
  role    = each.value.role
  member  = each.value.member
}

resource "google_project_iam_member" "grafana_readers" {
  for_each = local.grafana_roles
  project  = var.project_id
  role     = each.value
  member   = "serviceAccount:${google_service_account.grafana.email}"
}

resource "google_service_account_iam_member" "otel_wi" {
  service_account_id = google_service_account.otel.name
  role               = "roles/iam.workloadIdentityUser"
  member             = "serviceAccount:${var.project_id}.svc.id.goog[${var.namespace}/measurement-otel]"
}

resource "google_service_account_iam_member" "grafana_wi" {
  service_account_id = google_service_account.grafana.name
  role               = "roles/iam.workloadIdentityUser"
  member             = "serviceAccount:${var.project_id}.svc.id.goog[${var.namespace}/measurement-grafana]"
}

resource "google_monitoring_dashboard" "measurement" {
  dashboard_json = jsonencode({
    displayName = "Measurement System — GKE"
    gridLayout = {
      columns = 2
      widgets = [
        {
          title = "API / App container restarts"
          xyChart = {
            dataSets = [{
              timeSeriesQuery = {
                timeSeriesFilter = {
                  filter = "resource.type=\"k8s_container\" AND resource.labels.cluster_name=\"${var.cluster_name}\" AND metric.type=\"kubernetes.io/container/restart_count\" AND (resource.labels.container_name=\"api\" OR resource.labels.container_name=\"app\")"
                  aggregation = {
                    alignmentPeriod  = "60s"
                    perSeriesAligner = "ALIGN_RATE"
                    groupByFields    = ["resource.label.container_name", "resource.label.pod_name"]
                  }
                }
              }
              plotType = "LINE"
            }]
          }
        },
        {
          title = "Container CPU request utilization"
          xyChart = {
            dataSets = [{
              timeSeriesQuery = {
                timeSeriesFilter = {
                  filter = "resource.type=\"k8s_container\" AND resource.labels.cluster_name=\"${var.cluster_name}\" AND metric.type=\"kubernetes.io/container/cpu/request_utilization\" AND resource.labels.namespace_name=\"${var.namespace}\""
                  aggregation = {
                    alignmentPeriod  = "60s"
                    perSeriesAligner = "ALIGN_MEAN"
                    groupByFields    = ["resource.label.container_name"]
                  }
                }
              }
              plotType = "LINE"
            }]
          }
        },
        {
          title = "Container memory request utilization"
          xyChart = {
            dataSets = [{
              timeSeriesQuery = {
                timeSeriesFilter = {
                  filter = "resource.type=\"k8s_container\" AND resource.labels.cluster_name=\"${var.cluster_name}\" AND metric.type=\"kubernetes.io/container/memory/request_utilization\" AND resource.labels.namespace_name=\"${var.namespace}\""
                  aggregation = {
                    alignmentPeriod  = "60s"
                    perSeriesAligner = "ALIGN_MEAN"
                    groupByFields    = ["resource.label.container_name"]
                  }
                }
              }
              plotType = "LINE"
            }]
          }
        },
        {
          title = "API HTTP server request duration (OTel)"
          xyChart = {
            dataSets = [{
              timeSeriesQuery = {
                prometheusQuery = "histogram_quantile(0.95, sum by (le) (rate(http_server_request_duration_seconds_bucket{job=\"measurement-api\"}[5m])))"
              }
              plotType = "LINE"
            }]
          }
        }
      ]
    }
  })
}

resource "google_monitoring_alert_policy" "container_restarts" {
  display_name = "Measurement — container restart rate"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Container restart rate > 0 for 5m"
    condition_threshold {
      filter          = "resource.type=\"k8s_container\" AND resource.labels.cluster_name=\"${var.cluster_name}\" AND resource.labels.namespace_name=\"${var.namespace}\" AND metric.type=\"kubernetes.io/container/restart_count\""
      duration        = "300s"
      comparison      = "COMPARISON_GT"
      threshold_value = 0
      aggregations {
        alignment_period   = "60s"
        per_series_aligner = "ALIGN_RATE"
        group_by_fields    = ["resource.label.pod_name", "resource.label.container_name"]
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "A container in the measurement namespace is restarting. Check Cloud Logging for the pod and Cloud Trace for recent failed spans."
    mime_type = "text/markdown"
  }
}

resource "google_logging_metric" "api_errors" {
  name   = "measurement_api_errors"
  filter = <<-EOT
    resource.type="k8s_container"
    resource.labels.cluster_name="${var.cluster_name}"
    resource.labels.namespace_name="${var.namespace}"
    resource.labels.container_name="api"
    severity>=ERROR
  EOT

  metric_descriptor {
    metric_kind = "DELTA"
    value_type  = "INT64"
    unit        = "1"
  }
}
