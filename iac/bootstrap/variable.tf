variable "project_id" {
    type = string
    description = "Google CloudプロジェクトID"
}

variable "environment" {
    type = string
    description = "環境名(dev, stg, prd)"
}

variable "region" {
    type = string
    default = "asia-northeast1"
    description = "Google Cloudリージョン"
}

variable "team" {
    type = string
    description = "ラベル作成用のチーム名"
}