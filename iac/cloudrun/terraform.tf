terraform {
  required_version = ">= 1.5.0"

  required_providers {
    google = {
      source  = "hashicorp/google"
      version = "~> 8.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }
  }

  # bootstrap で作成した GCS バケットを利用
  backend "gcs" {
    bucket = "mesurement-system-tfstate"
    prefix = "cloudrun"
  }
}
