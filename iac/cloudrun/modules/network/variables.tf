variable "project_id" {
  type        = string
  description = "Google Cloud プロジェクト ID"
}

variable "region" {
  type        = string
  description = "サブネットを配置するリージョン"
}

variable "network_name" {
  type        = string
  default     = "measurement-system-vpc"
  description = "VPC ネットワーク名"
}

variable "subnet_name" {
  type        = string
  default     = "measurement-system-subnet"
  description = "Cloud Run Direct VPC egress 用サブネット名"
}

variable "subnet_cidr" {
  type        = string
  default     = "10.10.0.0/24"
  description = "Cloud Run 用サブネット CIDR"
}

variable "psa_range_name" {
  type        = string
  default     = "measurement-system-psa"
  description = "Private Service Access 用 reserved range 名"
}

variable "psa_prefix_length" {
  type        = number
  default     = 16
  description = "PSA 用内部 IP レンジのプレフィックス長"
}
