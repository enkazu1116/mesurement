variable "name" {
  type        = string
  description = "Cloud Run サービス名"
}

variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "region" {
  type        = string
  description = "Cloud Run をデプロイするリージョン"
}

variable "image" {
  type        = string
  description = "Blazor コンテナイメージ URL（Artifact Registry 等）"
}

variable "service_account_email" {
  type        = string
  description = "ランタイムサービスアカウントの email（ルート側で作成・IAM 付与済み想定）"
}

variable "api_base_url" {
  type        = string
  description = "Blazor Api__BaseUrl（末尾 /api/ を含む）"
}

variable "container_port" {
  type        = number
  default     = 8080
  description = "コンテナが待ち受けるポート"
}

variable "cpu" {
  type        = string
  default     = "2"
  description = "CPU 上限"
}

variable "memory" {
  type        = string
  default     = "2Gi"
  description = "メモリ上限"
}

variable "allow_unauthenticated" {
  type        = bool
  default     = false
  description = "未認証（allUsers）からの呼び出しを許可するか（IAP 前面では false）"
}

variable "ingress" {
  type        = string
  default     = "INGRESS_TRAFFIC_ALL"
  description = "Cloud Run ingress（IAP LB 時は INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER）"
}

variable "env_vars" {
  type        = map(string)
  default     = {}
  description = "追加の環境変数（GOOGLE_CLOUD_PROJECT / Api__BaseUrl 等は自動付与）"
}

variable "timeout" {
  type        = string
  default     = "3600s"
  description = "リクエストタイムアウト（SignalR 向け）"
}

variable "concurrency" {
  type        = number
  default     = 80
  description = "インスタンスあたりの最大同時リクエスト数"
}

variable "min_instances" {
  type        = number
  default     = 0
  description = "最小インスタンス数（本番は 1 推奨）"
}

variable "max_instances" {
  type        = number
  default     = 10
  description = "最大インスタンス数"
}

variable "health_path" {
  type        = string
  default     = "/health"
  description = "startup / liveness probe のパス"
}

variable "aspnetcore_environment" {
  type        = string
  default     = "Production"
  description = "ASPNETCORE_ENVIRONMENT"
}

variable "otel_service_name" {
  type        = string
  default     = "measurement-app"
  description = "OTEL_SERVICE_NAME"
}

variable "otel_resource_attributes" {
  type        = string
  default     = "service.namespace=measurement,deployment.environment=cloudrun"
  description = "OTEL_RESOURCE_ATTRIBUTES"
}

variable "path_base" {
  type        = string
  default     = ""
  description = "アプリの PathBase。カスタムドメイン直下は空。IIS 互換は /MeasurementSystem"
}

variable "enable_otel_sidecar" {
  type        = bool
  default     = true
  description = "Google-Built OTel Collector サイドカーを同居させ、トレース・ログ・メトリクスを Cloud へ送るか"
}

variable "otel_collector_config" {
  type        = string
  default     = ""
  description = "OTel Collector の設定 YAML（API と共通の modules/server/otel_collector_config.yaml をルートから渡す）"
}

variable "collector_cpu" {
  type        = string
  default     = "1"
  description = "OTel Collector サイドカーの CPU 上限"
}

variable "collector_memory" {
  type        = string
  default     = "512Mi"
  description = "OTel Collector サイドカーのメモリ上限"
}
