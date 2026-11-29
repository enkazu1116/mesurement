terraform {
  required_version = ">= 1.5.0"

  required_providers {
    google = {
      source  = "hashicorp/google"
      version = "~> 8.0"
    }
  }

  # bootstrap で作成した GCS。bucket / prefix は init 時に指定する。
  # 例: terraform init -backend-config="bucket=${PROJECT_ID}-tfstate" -backend-config="prefix=cicd"
  backend "gcs" {}
}
