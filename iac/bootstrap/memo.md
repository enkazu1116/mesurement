# GCS
uniform_bucket_level_accessをTrueにすることで、UBAを有効化し、
Access Control Listガム効果される。
すべてのアクセス制御がIAMポリシーで管理可能となる。

[参考](https://www.securify.jp/blog/gcp-gcs-04/)

# CMEK: Customer Managed Encryption Keys
デフォルト → GMEK
これはGoogle Cloudが管理する暗号鍵。
CMEK → こちらで暗号化キーの制御を行う。

## メリット
GCSのIAM権限・Cloud KMSの暗号鍵へのアクセス権限も必要となり、二要素認証のような多層防御を実現
[参考](https://www.securify.jp/blog/gcp-gcs-03/)