locals {
  # dev / prod が同じ GCP プロジェクトにあるため、表示名に環境名を入れて区別する
  title_prefix = "Mesurement System [${var.environment}]"

  # サービス単位で同じ監視を掛ける対象（Blazor はサービス名が空なら対象外）
  services = merge(
    { api = { name = var.service_name, label = "API" } },
    var.app_service_name != "" ? { app = { name = var.app_service_name, label = "Blazor" } } : {},
  )

  uptime_enabled = var.enable_uptime_check && var.api_service_url != ""
  api_host       = trimsuffix(trimprefix(var.api_service_url, "https://"), "/")
}

# Monitoring: 通知チャネルを作成
resource "google_monitoring_notification_channel" "email" {
  project      = var.project_id
  display_name = "Mesurement System Email"
  type         = "email"
  labels = {
    email_address = var.alert_email
  }
}

# ---------------------------------------------------------------------------
# サービス共通（API / Blazor）
# ---------------------------------------------------------------------------

# 旧アドレス（API 専用）から for_each へ移す（destroy/recreate を避ける）
moved {
  from = google_monitoring_alert_policy.api_error_logs
  to   = google_monitoring_alert_policy.error_logs["api"]
}

moved {
  from = google_monitoring_alert_policy.api_5xx
  to   = google_monitoring_alert_policy.response_5xx["api"]
}

moved {
  from = google_monitoring_alert_policy.api_startup_latency
  to   = google_monitoring_alert_policy.startup_latency["api"]
}

moved {
  from = google_monitoring_alert_policy.api_startup_failure
  to   = google_monitoring_alert_policy.startup_failure["api"]
}

# Monitoring: ログベース アラート（ERROR 以上）
resource "google_monitoring_alert_policy" "error_logs" {
  for_each = local.services

  project      = var.project_id
  display_name = "${local.title_prefix} ${each.value.label} Error Logs"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run ERROR logs"
    condition_matched_log {
      filter = <<-EOT
        resource.type="cloud_run_revision"
        resource.labels.service_name="${each.value.name}"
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
      Cloud Run ${each.value.label}（${each.value.name}）で ERROR 以上のログを検知しました。
      - message: $${log.extracted_label.message}
      - error: $${log.extracted_label.error}
      - 調査手順: docs/runbooks/inquiry-tracing.md
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = each.value.name
  }
}

# Monitoring: レスポンスコード（5xx）
resource "google_monitoring_alert_policy" "response_5xx" {
  for_each = local.services

  project      = var.project_id
  display_name = "${local.title_prefix} ${each.value.label} 5xx Responses"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run 5xx response count"
    condition_threshold {
      filter = <<-EOT
        resource.type = "cloud_run_revision"
        AND resource.labels.service_name = "${each.value.name}"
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
      Cloud Run ${each.value.label} で 5xx レスポンスが ${var.alert_5xx_count} 件 / 5分 を超えました。
      - service: ${each.value.name}
      - metric: run.googleapis.com/request_count (response_code_class=5xx)
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = each.value.name
    alert_type  = "response_5xx"
  }
}

# Monitoring: 起動（コールドスタート遅延）
# 純粋な「起動失敗」メトリクスは無いため、startup_latencies で異常な起動時間を検知する
resource "google_monitoring_alert_policy" "startup_latency" {
  for_each = local.services

  project      = var.project_id
  display_name = "${local.title_prefix} ${each.value.label} Startup Latency"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run container startup latency P95"
    condition_threshold {
      filter = <<-EOT
        resource.type = "cloud_run_revision"
        AND resource.labels.service_name = "${each.value.name}"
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
      Cloud Run ${each.value.label} のコンテナ起動レイテンシ P95 が ${var.alert_startup_latency_ms}ms を超過しました（コールドスタート遅延）。
      - service: ${each.value.name}
      - metric: run.googleapis.com/container/startup_latencies
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = each.value.name
    alert_type  = "startup_latency"
  }
}

# Monitoring: 起動失敗（ログベース）
# コンテナが PORT 待受に失敗した等はメトリクスよりログの方が確実
resource "google_monitoring_alert_policy" "startup_failure" {
  for_each = local.services

  project      = var.project_id
  display_name = "${local.title_prefix} ${each.value.label} Startup Failure"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run container failed to start"
    condition_matched_log {
      filter = <<-EOT
        resource.type="cloud_run_revision"
        resource.labels.service_name="${each.value.name}"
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
      Cloud Run ${each.value.label} のコンテナ起動失敗ログを検知しました。
      - service: ${each.value.name}
      - イメージ・PORT・起動コマンド・依存サービスを確認してください
      - カナリア中であれば新リビジョンにはトラフィックが流れていません（Cloud Build のログを確認）
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = each.value.name
    alert_type  = "startup_failure"
  }
}

# ---------------------------------------------------------------------------
# API のみ
# ---------------------------------------------------------------------------

# Monitoring: レイテンシ（P95）
# Blazor Server は WebSocket が長時間リクエストとして計上されるため対象外
resource "google_monitoring_alert_policy" "api_latency" {
  project      = var.project_id
  display_name = "${local.title_prefix} API Latency (P95)"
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

# ---------------------------------------------------------------------------
# デプロイ・ジョブ
# ---------------------------------------------------------------------------

# カナリアの自動ロールバック（Cloud Build のログに canary-deploy.sh が出す行を拾う）
resource "google_monitoring_alert_policy" "canary_rollback" {
  project      = var.project_id
  display_name = "${local.title_prefix} Canary Rollback"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Canary deploy rolled back"
    condition_matched_log {
      filter = <<-EOT
        resource.type="build"
        textPayload:"CANARY_ROLLBACK service=ms-${var.environment}-"
      EOT
      label_extractors = {
        detail = "REGEXP_EXTRACT(textPayload, \"CANARY_ROLLBACK (.*)\")"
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
      カナリアリリースが自動でロールバックされました。旧リビジョンが 100% のトラフィックを受けています。
      - detail: $${log.extracted_label.detail}
      - Cloud Build のログで canary_gate の判定結果（5xx 割合・P95）を確認してください
      - 原因を直して再デプロイすれば、カナリアから再開します
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    alert_type  = "canary_rollback"
  }
}

# スキーマ移行ジョブの失敗（デプロイ外で手動実行した場合も拾う）
resource "google_monitoring_alert_policy" "migrate_job_failure" {
  count = var.migrate_job_name != "" ? 1 : 0

  project      = var.project_id
  display_name = "${local.title_prefix} Migration Job Failure"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "Cloud Run Job ERROR logs"
    condition_matched_log {
      filter = <<-EOT
        resource.type="cloud_run_job"
        resource.labels.job_name="${var.migrate_job_name}"
        severity>=ERROR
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
      スキーマ移行ジョブ（${var.migrate_job_name}）で ERROR ログを検知しました。
      デプロイ中であればアプリは更新されていません。マイグレーションの内容と DB 権限を確認してください。
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    alert_type  = "migrate_job_failure"
  }
}

# ---------------------------------------------------------------------------
# 外形監視（Uptime check）
# API は未認証アクセスを許可していないため、Monitoring のサービスエージェントが
# OIDC トークンで /health（DB 接続確認込み）を呼ぶ。
# ---------------------------------------------------------------------------

resource "google_cloud_run_v2_service_iam_member" "uptime_invoker" {
  count = local.uptime_enabled ? 1 : 0

  project  = var.project_id
  location = var.region
  name     = var.service_name
  role     = "roles/run.invoker"
  member   = "serviceAccount:service-${data.google_project.this.number}@gcp-sa-monitoring-notification.iam.gserviceaccount.com"
}

resource "google_monitoring_uptime_check_config" "api_health" {
  count = local.uptime_enabled ? 1 : 0

  project      = var.project_id
  display_name = "${local.title_prefix} API /health"
  timeout      = "10s"
  period       = var.uptime_check_period
  # 最低 3 リージョン必要。費用と起動回数を抑えるため 3 つに絞る
  selected_regions = ["ASIA_PACIFIC", "USA_OREGON", "EUROPE"]

  http_check {
    path         = "/health"
    port         = 443
    use_ssl      = true
    validate_ssl = true

    service_agent_authentication {
      type = "OIDC_TOKEN"
    }

    accepted_response_status_codes {
      status_class = "STATUS_CLASS_2XX"
    }
  }

  monitored_resource {
    type = "uptime_url"
    labels = {
      project_id = var.project_id
      host       = local.api_host
    }
  }

  depends_on = [google_cloud_run_v2_service_iam_member.uptime_invoker]
}

resource "google_monitoring_alert_policy" "api_uptime" {
  count = local.uptime_enabled ? 1 : 0

  project      = var.project_id
  display_name = "${local.title_prefix} API Uptime"
  combiner     = "OR"
  enabled      = true

  conditions {
    display_name = "API /health failing from multiple regions"
    condition_threshold {
      filter = <<-EOT
        metric.type = "monitoring.googleapis.com/uptime_check/check_passed"
        AND metric.labels.check_id = "${google_monitoring_uptime_check_config.api_health[0].uptime_check_id}"
        AND resource.type = "uptime_url"
      EOT

      comparison      = "COMPARISON_GT"
      threshold_value = 1
      duration        = "0s"

      aggregations {
        alignment_period     = var.uptime_check_period
        per_series_aligner   = "ALIGN_NEXT_OLDER"
        cross_series_reducer = "REDUCE_COUNT_FALSE"
        group_by_fields      = ["resource.label.host"]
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
      API の /health が複数リージョンから失敗しています（DB 接続を含む）。
      - service: ${var.service_name}
      - Cloud SQL の状態、直近のデプロイ（カナリア）、VPC egress を確認してください
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "uptime"
  }
}

# ---------------------------------------------------------------------------
# SLO（API 可用性）とエラーバジェット消費速度アラート
# 5xx 件数の固定閾値より、トラフィック量に応じた「異常な速さでの失敗」を拾える。
# トラフィックが少ない環境では 1 件の 5xx で発火しやすいので dev では無効を推奨。
# ---------------------------------------------------------------------------

resource "google_monitoring_custom_service" "api" {
  count = var.enable_slo ? 1 : 0

  project      = var.project_id
  service_id   = "${var.service_name}-svc"
  display_name = "${local.title_prefix} API"
}

resource "google_monitoring_slo" "api_availability" {
  count = var.enable_slo ? 1 : 0

  project             = var.project_id
  service             = google_monitoring_custom_service.api[0].service_id
  slo_id              = "${var.service_name}-availability"
  display_name        = "${local.title_prefix} API availability (non-5xx)"
  goal                = var.slo_availability_goal
  rolling_period_days = 28

  request_based_sli {
    good_total_ratio {
      total_service_filter = join(" AND ", [
        "metric.type=\"run.googleapis.com/request_count\"",
        "resource.type=\"cloud_run_revision\"",
        "resource.labels.service_name=\"${var.service_name}\"",
      ])
      bad_service_filter = join(" AND ", [
        "metric.type=\"run.googleapis.com/request_count\"",
        "resource.type=\"cloud_run_revision\"",
        "resource.labels.service_name=\"${var.service_name}\"",
        "metric.labels.response_code_class=\"5xx\"",
      ])
    }
  }
}

resource "google_monitoring_alert_policy" "api_slo_burn" {
  count = var.enable_slo ? 1 : 0

  project      = var.project_id
  display_name = "${local.title_prefix} API Error Budget Burn"
  combiner     = "OR"
  enabled      = true

  # 速い消費: 1 時間でバジェットの約 2% を消費するペース
  conditions {
    display_name = "Fast burn (1h, x14.4)"
    condition_threshold {
      filter          = "select_slo_burn_rate(\"${google_monitoring_slo.api_availability[0].name}\", \"3600s\")"
      comparison      = "COMPARISON_GT"
      threshold_value = 14.4
      duration        = "0s"
    }
  }

  # 遅い消費: 6 時間でバジェットの約 5% を消費するペース
  conditions {
    display_name = "Slow burn (6h, x6)"
    condition_threshold {
      filter          = "select_slo_burn_rate(\"${google_monitoring_slo.api_availability[0].name}\", \"21600s\")"
      comparison      = "COMPARISON_GT"
      threshold_value = 6
      duration        = "0s"
    }
  }

  alert_strategy {
    auto_close = "3600s"
  }

  notification_channels = [
    google_monitoring_notification_channel.email.id,
  ]

  documentation {
    content   = <<-EOT
      API 可用性 SLO（目標 ${var.slo_availability_goal * 100}%）のエラーバジェットが速いペースで消費されています。
      - 直近のデプロイ、Cloud SQL、外部依存（GCS / Identity Platform）を確認してください
      - 個別の失敗リクエストは Cloud Trace で ms.inquiry_id / enduser.id から辿れます（docs/runbooks/inquiry-tracing.md）
    EOT
    mime_type = "text/markdown"
  }

  user_labels = {
    environment = var.environment
    service     = var.service_name
    alert_type  = "slo_burn"
  }
}
