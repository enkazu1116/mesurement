# Monitoring: 通知チャネルを作成
resource "google_monitoring_notification_channel" "email" {
  project      = var.project_id
  display_name = "Mesurement System Email"
  type         = "email"
  labels = {
    email_address = var.alert_email
  }
}

# Monitoring: ログベース アラートを作成
resource "google_monitoring_alert_policy" "api_error_logs" {
  project      = var.project_id
  display_name = "Mesurement System API Error Logs"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run ERROR logs"
    condition_matched_log {
      filter = <<-EOT
        resource.type="cloud_run_revision"
        resource.labels.service_name="${var.service_name}"
        severity>=ERROR
      EOT
      label_extractors = {
        message = "EXTRACT(jsonPayload.message)"
        error   = "EXTRACT(jsonPayload.error)"
      }
    }
  }

  alert_strategy {
    notification_prompts = ["OPENED"]
    notification_rate_limit {
      period = "300s"
    }
    auto_close = "1800s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      Cloud Run API で ERROR 以上のログを検知しました。
      - message: $${log.extracted_label.message}
      - error: $${log.extracted_label.error}
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
  }
}

# Monitoring: レイテンシ（P95）
resource "google_monitoring_alert_policy" "api_latency" {
  project      = var.project_id
  display_name = "Mesurement System API Latency (P95)"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run request latency P95"
    condition_threshold {
      filter = <<-EOT
        resource.type = "cloud_run_revision"
        AND resource.labels.service_name = "${var.service_name}"
        AND metric.type = "run.googleapis.com/request_latencies"
      EOT

      comparison      = "COMPARISON_GT"
      threshold_value = var.alert_latency_p95_ms
      duration        = "60s"

      aggregations {
        alignment_period     = "60s"
        per_series_aligner   = "ALIGN_DELTA"
        cross_series_reducer = "REDUCE_PERCENTILE_95"
        group_by_fields      = ["resource.label.service_name"]
      }

      trigger {
        count = 1
      }
    }
  }

  alert_strategy {
    auto_close = "1800s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      Cloud Run API のリクエストレイテンシ P95 が ${var.alert_latency_p95_ms}ms を超過しました。
      - service: ${var.service_name}
      - metric: run.googleapis.com/request_latencies
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "latency"
  }
}

# Monitoring: レスポンスコード（5xx）
resource "google_monitoring_alert_policy" "api_5xx" {
  project      = var.project_id
  display_name = "Mesurement System API 5xx Responses"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run 5xx response count"
    condition_threshold {
      filter = <<-EOT
        resource.type = "cloud_run_revision"
        AND resource.labels.service_name = "${var.service_name}"
        AND metric.type = "run.googleapis.com/request_count"
        AND metric.labels.response_code_class = "5xx"
      EOT

      comparison      = "COMPARISON_GT"
      threshold_value = var.alert_5xx_count
      duration        = "0s"

      aggregations {
        alignment_period     = "300s"
        per_series_aligner   = "ALIGN_DELTA"
        cross_series_reducer = "REDUCE_SUM"
        group_by_fields      = ["resource.label.service_name"]
      }

      trigger {
        count = 1
      }
    }
  }

  alert_strategy {
    auto_close = "1800s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      Cloud Run API で 5xx レスポンスが ${var.alert_5xx_count} 件 / 5分 を超えました。
      - service: ${var.service_name}
      - metric: run.googleapis.com/request_count (response_code_class=5xx)
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "response_5xx"
  }
}

# Monitoring: 起動（コールドスタート遅延）
# 純粋な「起動失敗」メトリクスは無いため、startup_latencies で異常な起動時間を検知する
resource "google_monitoring_alert_policy" "api_startup_latency" {
  project      = var.project_id
  display_name = "Mesurement System API Startup Latency"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run container startup latency P95"
    condition_threshold {
      filter = <<-EOT
        resource.type = "cloud_run_revision"
        AND resource.labels.service_name = "${var.service_name}"
        AND metric.type = "run.googleapis.com/container/startup_latencies"
      EOT

      comparison      = "COMPARISON_GT"
      threshold_value = var.alert_startup_latency_ms
      duration        = "0s"

      aggregations {
        alignment_period     = "300s"
        per_series_aligner   = "ALIGN_DELTA"
        cross_series_reducer = "REDUCE_PERCENTILE_95"
        group_by_fields      = ["resource.label.service_name"]
      }

      trigger {
        count = 1
      }
    }
  }

  alert_strategy {
    auto_close = "1800s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      Cloud Run API のコンテナ起動レイテンシ P95 が ${var.alert_startup_latency_ms}ms を超過しました（コールドスタート遅延）。
      - service: ${var.service_name}
      - metric: run.googleapis.com/container/startup_latencies
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "startup_latency"
  }
}

# Monitoring: 起動失敗（ログベース）
# コンテナが PORT 待受に失敗した等はメトリクスよりログの方が確実
resource "google_monitoring_alert_policy" "api_startup_failure" {
  project      = var.project_id
  display_name = "Mesurement System API Startup Failure"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run container failed to start"
    condition_matched_log {
      filter = <<-EOT
        resource.type="cloud_run_revision"
        resource.labels.service_name="${var.service_name}"
        (
          textPayload:"Container failed to start"
          OR textPayload:"failed to start and listen"
          OR textPayload:"The user-provided container failed to start"
          OR jsonPayload.message:"Container failed to start"
        )
      EOT
    }
  }

  alert_strategy {
    notification_prompts = ["OPENED"]
    notification_rate_limit {
      period = "300s"
    }
    auto_close = "1800s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      Cloud Run API のコンテナ起動失敗ログを検知しました。
      - service: ${var.service_name}
      - イメージ・PORT・起動コマンド・依存サービスを確認してください
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "startup_failure"
  }
}
