# Cloud Armor（WAF）: Blazor HTTPS LB の Backend Service に紐付ける
resource "google_compute_security_policy" "blazor" {
  count = var.enable_cloud_armor ? 1 : 0

  project     = var.project_id
  name        = "${var.name_prefix}-blazor-armor"
  description = "Cloud Armor WAF for Blazor (${var.name_prefix})"
  type        = "CLOUD_ARMOR"

  advanced_options_config {
    json_parsing = "STANDARD"
    log_level    = var.cloud_armor_verbose_logging ? "VERBOSE" : "NORMAL"
  }

  dynamic "adaptive_protection_config" {
    for_each = var.enable_adaptive_protection ? [1] : []
    content {
      layer_7_ddos_defense_config {
        enable          = true
        rule_visibility = "STANDARD"
      }
    }
  }

  # 1 IP あたりのレート制限（SignalR 再接続を考慮して緩め）
  rule {
    action   = "throttle"
    priority = 1000
    match {
      versioned_expr = "SRC_IPS_V1"
      config {
        src_ip_ranges = ["*"]
      }
    }
    rate_limit_options {
      conform_action = "allow"
      exceed_action  = "deny(429)"
      enforce_on_key = "IP"
      rate_limit_threshold {
        count        = var.rate_limit_requests_per_interval
        interval_sec = var.rate_limit_interval_sec
      }
    }
    description = "Per-IP request throttle"
  }

  # OWASP CRS 4.22 preconfigured WAF（sensitivity が低いほど誤検知が少ない）
  rule {
    action   = "deny(403)"
    priority = 2000
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('sqli-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP SQLi (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2100
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('xss-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP XSS (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2200
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('lfi-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP LFI (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2300
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('rfi-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP RFI (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2400
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('rce-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP RCE (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2500
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('protocolattack-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP protocol attack (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2600
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('scannerdetection-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP scanner detection (CRS 4.22)"
  }

  rule {
    action   = "deny(403)"
    priority = 2700
    preview  = var.waf_preview_mode
    match {
      expr {
        expression = "evaluatePreconfiguredWaf('sessionfixation-v422-stable', {'sensitivity': ${var.waf_sensitivity}})"
      }
    }
    description = "OWASP session fixation (CRS 4.22)"
  }

  # 既定許可（必須）
  rule {
    action   = "allow"
    priority = 2147483647
    match {
      versioned_expr = "SRC_IPS_V1"
      config {
        src_ip_ranges = ["*"]
      }
    }
    description = "Default allow"
  }
}
