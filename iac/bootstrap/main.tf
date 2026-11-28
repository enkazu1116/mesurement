# 初回実行時は、コメントアウトして実行
# 以降は、bootstrap自体もGCSに載せて管理下にいれる
/**
terraform {
  backend "gcs" {
    bucket = "mesurement-system-tfstate"
    prefix = "bootstrap"
  }
}
*/