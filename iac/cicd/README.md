# CI/CD（Cloud Build）

インフラ（Terraform）とアプリ（Docker → Artifact Registry → Cloud Run）のパイプラインです。bootstrap（tfstate バケット）と `iac/cloudrun` の初回 apply のあとに、このスタックを apply します。

## 前提

1. [`iac/bootstrap`](../bootstrap) で `${PROJECT_ID}-tfstate`（CMEK）作成済み
2. [`iac/cloudrun`](../cloudrun) で AR（`ms-<env>-images`）と Cloud Run（`ms-<env>-api` / `ms-<env>-app`）作成済み  
   ※アプリデプロイは **既存サービスのイメージ更新**。未作成なら先に Terraform。
3. GCP Console で **Cloud Build ↔ GitHub** の 2nd gen 接続を作成済み
4. Secret Manager に `tf-ci-alert-email` のバージョンを追加済み（cicd apply 後でも可）

## GitHub 接続（初回・コンソール）

1. Cloud Build → リポジトリ → **ホスト接続を作成**（GitHub）
2. 対象リポジトリをリンク（またはこの Terraform の `google_cloudbuildv2_repository` に任せる）
3. 接続リソース名を控える  
   例: `projects/PROJECT/locations/asia-northeast1/connections/github-connection`

## Apply（cicd）

```bash
cd iac/cicd

terraform init \
  -backend-config="bucket=${PROJECT_ID}-tfstate" \
  -backend-config="prefix=cicd"

terraform apply \
  -var="project_id=$PROJECT_ID" \
  -var="github_owner=YOUR_ORG_OR_USER" \
  -var="github_repo=mesurement-system" \
  -var="repository_connection=projects/$PROJECT_ID/locations/asia-northeast1/connections/CONNECTION_NAME" \
  -var="tfstate_kms_key_id=projects/$PROJECT_ID/locations/asia-northeast1/keyRings/measurement-tfstate/cryptoKeys/measurement-tfstate"
```

### Secret の値

```bash
# 必須: Monitoring アラート通知先
printf '%s' 'ops@example.com' | gcloud secrets versions add tf-ci-alert-email --data-file=-

# IAP を使う場合のみ
printf '%s' 'OAUTH_CLIENT_SECRET' | gcloud secrets versions add tf-ci-iap-oauth-client-secret --data-file=-
```

## フロー全体

```text
[インフラ]
PR（iac/**） → iac-tf-plan（dev）
main merge（iac/**） → iac-tf-apply-dev
手動 + 承認 → iac-tf-apply-prod

[アプリ]
PR（API/Blazor） → app-ci（test + docker build）
main merge（API/Blazor） → app-deploy-dev
  （test → build → push AR → Cloud Run update）
手動 + 承認 → app-deploy-prod
```

## トリガー（インフラ）

| 名前 | 発火 | 内容 |
|------|------|------|
| `iac-tf-plan` | `main` 向け PR + `iac/**` | `terraform plan`（dev state） |
| `iac-tf-apply-dev` | `main` push + `iac/**` | `plan` → `apply`（dev） |
| `iac-tf-apply-prod` | **手動** + **承認必須** | `plan` → `apply`（prod） |

## トリガー（アプリ）

| 名前 | 発火 | 内容 |
|------|------|------|
| `app-ci` | `main` 向け PR + API/Blazor | テスト + Docker ビルド（デプロイなし） |
| `app-deploy-dev` | `main` push + API/Blazor | テスト → AR push → Cloud Run（dev）更新 |
| `app-deploy-prod` | **手動** + **承認必須** | 同上（prod） |

設定ファイル: [`iac/cloudbuild/app-ci.yaml`](../cloudbuild/app-ci.yaml) / [`app-deploy.yaml`](../cloudbuild/app-deploy.yaml)

デプロイ先イメージ例（dev）:

- `…/ms-dev-images/mesurement-system:dev`
- `…/ms-dev-images/mesurement-system-app:dev`
- 加えてコミット SHA タグ

Identity Platform を dev / prod の両方で独立に有効にする場合は、**ステージごとに別 GCP プロジェクト**（別 `PROJECT_ID`・別 tfstate バケット）を使う。同一プロジェクトだと IdP 設定が 1 系統しか持てず、両 state から管理すると競合する。

### prod 手動デプロイ

1. dev で E2E・手動確認が終わっていること
2. インフラ変更があれば先に `iac-tf-apply-prod`
3. アプリ:

```bash
gcloud builds triggers run app-deploy-prod \
  --region=asia-northeast1 \
  --branch=main
```

4. 承認者が Cloud Build の承認 UI で Approve  
   （承認者には `roles/cloudbuild.builds.approver` が必要）
