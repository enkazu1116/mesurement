locals {
  notification_channel_ids = compact(concat(
    var.alert_email != "" ? [google_monitoring_notification_channel.email[0].id] : [],
    var.alert_webhook_url != "" ? [google_monitoring_notification_channel.webhook[0].id] : [],
  ))
}

resource "google_monitoring_notification_channel" "email" {
  count        = var.alert_email != "" ? 1 : 0
  display_name = "Measurement alert email"
  type         = "email"

  labels = {
    email_address = var.alert_email
  }
}

resource "google_monitoring_notification_channel" "webhook" {
  count        = var.alert_webhook_url != "" ? 1 : 0
  display_name = "Measurement alert webhook (Slack/etc.)"
  type         = "webhook_tokenauth"

  labels = {
    url = var.alert_webhook_url
  }
}

resource "google_monitoring_alert_policy" "container_restarts" {
  display_name = "Measurement — container restart rate"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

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
    content   = "A container in the measurement namespace is restarting. Check Cloud Logging / Trace, then roll back the active release slot or canary."
    mime_type = "text/markdown"
  }
}

resource "google_monitoring_alert_policy" "api_error_logs" {
  display_name = "Measurement — API error log rate"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

  conditions {
    display_name = "API ERROR logs > 5 / 5m"
    condition_threshold {
      filter          = "metric.type=\"logging.googleapis.com/user/measurement_api_errors\" AND resource.type=\"k8s_container\""
      duration        = "300s"
      comparison      = "COMPARISON_GT"
      threshold_value = 5
      aggregations {
        alignment_period   = "60s"
        per_series_aligner = "ALIGN_RATE"
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "API containers are emitting ERROR logs. Inspect Cloud Logging (container_name=api) and recent Cloud Trace spans."
    mime_type = "text/markdown"
  }

  depends_on = [google_logging_metric.api_errors]
}

resource "google_monitoring_alert_policy" "memory_pressure" {
  display_name = "Measurement — container memory pressure"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

  conditions {
    display_name = "Memory request utilization > 90% for 10m"
    condition_threshold {
      filter          = "resource.type=\"k8s_container\" AND resource.labels.cluster_name=\"${var.cluster_name}\" AND resource.labels.namespace_name=\"${var.namespace}\" AND metric.type=\"kubernetes.io/container/memory/request_utilization\""
      duration        = "600s"
      comparison      = "COMPARISON_GT"
      threshold_value = 0.9
      aggregations {
        alignment_period   = "60s"
        per_series_aligner = "ALIGN_MEAN"
        group_by_fields    = ["resource.label.container_name", "resource.label.pod_name"]
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "A container is near its memory request and may OOMKill. Raise requests or roll back the latest release."
    mime_type = "text/markdown"
  }
}

resource "google_monitoring_alert_policy" "sql_cpu" {
  count = var.sql_instance_name != "" ? 1 : 0

  display_name = "Measurement — Cloud SQL CPU high"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

  conditions {
    display_name = "Cloud SQL CPU > 80% for 10m"
    condition_threshold {
      filter          = "resource.type=\"cloudsql_database\" AND resource.labels.database_id=\"${var.project_id}:${var.sql_instance_name}\" AND metric.type=\"cloudsql.googleapis.com/database/cpu/utilization\""
      duration        = "600s"
      comparison      = "COMPARISON_GT"
      threshold_value = 0.8
      aggregations {
        alignment_period   = "60s"
        per_series_aligner = "ALIGN_MEAN"
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "Cloud SQL CPU is elevated. Move environment toward prod (larger tier) or investigate slow queries."
    mime_type = "text/markdown"
  }
}

resource "google_monitoring_alert_policy" "sql_disk" {
  count = var.sql_instance_name != "" ? 1 : 0

  display_name = "Measurement — Cloud SQL disk high"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

  conditions {
    display_name = "Cloud SQL disk utilization > 80% for 10m"
    condition_threshold {
      filter          = "resource.type=\"cloudsql_database\" AND resource.labels.database_id=\"${var.project_id}:${var.sql_instance_name}\" AND metric.type=\"cloudsql.googleapis.com/database/disk/utilization\""
      duration        = "600s"
      comparison      = "COMPARISON_GT"
      threshold_value = 0.8
      aggregations {
        alignment_period   = "60s"
        per_series_aligner = "ALIGN_MEAN"
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "Cloud SQL disk is filling up. staging/prod profiles enable disk_autoresize; otherwise increase disk_size_gb."
    mime_type = "text/markdown"
  }
}

resource "google_monitoring_uptime_check_config" "web" {
  count = var.uptime_check_host != "" ? 1 : 0

  display_name = "Measurement web /health"
  timeout      = "10s"
  period       = "60s"

  http_check {
    path           = "/health"
    port           = 80
    use_ssl        = false
    request_method = "GET"
  }

  monitored_resource {
    type = "uptime_url"
    labels = {
      project_id = var.project_id
      host       = var.uptime_check_host
    }
  }
}

resource "google_monitoring_alert_policy" "web_uptime" {
  count = var.uptime_check_host != "" ? 1 : 0

  display_name = "Measurement — web uptime check failing"
  combiner     = "OR"
  enabled      = true

  notification_channels = local.notification_channel_ids

  conditions {
    display_name = "Uptime check failure"
    condition_threshold {
      filter          = "metric.type=\"monitoring.googleapis.com/uptime_check/check_passed\" AND resource.type=\"uptime_url\" AND metric.labels.check_id=\"${google_monitoring_uptime_check_config.web[0].uptime_check_id}\""
      duration        = "300s"
      comparison      = "COMPARISON_LT"
      threshold_value = 1
      aggregations {
        alignment_period     = "60s"
        per_series_aligner   = "ALIGN_NEXT_OLDER"
        cross_series_reducer = "REDUCE_COUNT_FALSE"
        group_by_fields      = ["resource.label.host"]
      }
      trigger {
        count = 1
      }
    }
  }

  documentation {
    content   = "External /health for the Blazor LoadBalancer is failing. Roll back the active release or inspect the LB and pods."
    mime_type = "text/markdown"
  }
}
