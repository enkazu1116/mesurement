# Cloud Run（API + Blazor）

`iac/cloudrun` は Measurement System API と Blazor Server を Cloud Run に載せるスタックです。

## 前提

1. `iac/bootstrap` で tfstate GCS（CMEK）を作成済み
2. Artifact Registry へイメージを push 済み（Cloud Run 作成時）
   - API: `…/ms-<env>-images/mesurement-system:<env>`
   - Blazor: `…/ms-<env>-images/mesurement-system-app:<env>`
3. CI 経由の場合は [`iac/cicd`](../cicd) をセットアップ済み（下記「CI フロー」）

## 2 ステージ構成（dev / prod）

同一モジュール群を、**state・tfvars・リソース名**でステージ分離します。同一 GCP プロジェクトでも共存できます。

| 項目 | dev | prod |
|------|-----|------|
| state prefix | `cloudrun/dev` | `cloudrun/prod` |
| tfvars | [`envs/dev.tfvars`](envs/dev.tfvars) | [`envs/prod.tfvars`](envs/prod.tfvars) |
| backend hcl | [`backends/dev.hcl`](backends/dev.hcl) | [`backends/prod.hcl`](backends/prod.hcl) |
| 名前プレフィックス | `ms-dev` | `ms-prod` |
| Cloud Run | `ms-dev-api` / `ms-dev-app` | `ms-prod-api` / `ms-prod-app` |
| Cloud SQL | `ms-dev-db` | `ms-prod-db` |
| VPC CIDR | `10.10.0.0/24` | `10.20.0.0/24` |
| プロジェクト共通（ログ保持・監査） | 管理しない | 管理する |

プロジェクト共通の制約:

- **Identity Platform** は GCP プロジェクトに 1 系統。dev / prod の両方で有効にする場合は **ステージごとに別 `project_id`（別 GCP プロジェクト）** にする。同一プロジェクトの両 state から `enable_identity_platform=true` にすると設定が取り合いになる。
- 同一プロジェクトに同居させる場合でも、アプリ（Cloud Run / SQL 等）は `ms-<env>-*` で分離できるが、IdP は共有 1 系統になる。
- `_Default` ログ保持・Cloud Run 監査設定は、同一プロジェクト同居時のみ `manage_*` で **どちらか一方**が管理。プロジェクトを分けるなら両方 `true` でよい。

`project_id` / `alert_email` は `-var` または Secret Manager（CI）で渡します。

### Identity Platform と Terraform state

**state で管理してよい（推奨）**です。Email/Password・認可ドメイン・SAML/OIDC をコード化でき、環境差分も tfvars で追えます。

注意点:

1. `google_identity_platform_config` はプロジェクト singleton。**1 プロジェクト = 1 state 所有者**にする。
2. IdP を持つスタックを `destroy` すると認証設定も消えるので、本番では削除保護・運用手順を別に持つ。
3. より厳密に分けるなら `iac/cloudrun` から切り出し、`iac/identity` のような専用 state にする手もある（今は cloudrun スタック内で十分）。

### 既存 state の移行（`prefix=cloudrun` → `cloudrun/dev`）

以前の固定 prefix `cloudrun` を使っている場合、トリガー有効化前に移行します。

```bash
cd iac/cloudrun

terraform init \
  -backend-config="bucket=${PROJECT_ID}-tfstate" \
  -backend-config="prefix=cloudrun" \
  -reconfigure
terraform state pull > /tmp/cloudrun-state.json

terraform init \
  -backend-config=backends/dev.hcl \
  -backend-config="bucket=${PROJECT_ID}-tfstate" \
  -reconfigure
terraform state push /tmp/cloudrun-state.json
rm /tmp/cloudrun-state.json
```

> リソース名が `ms-<env>-*` に変わったため、旧名のリソースは **置換（destroy/create）** になります。既存環境がある場合は計画的に移行してください。

## 手動 Apply

```bash
cd iac/cloudrun
export PROJECT_ID=your-project
export ALERT_EMAIL=ops@example.com   # .env でも可

# 推奨: ステージ指定ラッパ
./scripts/tf-env.sh dev init -reconfigure
./scripts/tf-env.sh dev plan
./scripts/tf-env.sh dev apply

./scripts/tf-env.sh prod init -reconfigure
./scripts/tf-env.sh prod plan
./scripts/tf-env.sh prod apply
```

イメージ push 後に `envs/<env>.tfvars` の `deploy_cloud_run` / `deploy_cloud_run_web` を `true` にして再 apply します。

Blazor UI は IAP 有効時は output `blazor_https_url`、無効時は `app_base_url`（`https://…run.app/MeasurementSystem`）を開きます。

## CI フロー（Cloud Build）

トリガー定義: [`iac/cicd`](../cicd)

```text
[インフラ] PR iac/** → plan(dev) → main → apply(dev) → 手動承認 → apply(prod)
[アプリ]   PR app/** → test+build → main → deploy(dev) → 手動承認 → deploy(prod)
```

アプリデプロイ（`app-deploy-*`）は Artifact Registry へ push したうえで `ms-<env>-api` / `ms-<env>-app` のイメージを更新します。先に Cloud Run サービスが Terraform で存在している必要があります。

詳細は [`iac/cicd/README.md`](../cicd/README.md)。

## DB スキーマ管理（EF Core Migrations + Cloud Run Jobs）

スキーマの正本は `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Data/Migrations` です。pg_dump や手書き SQL は使いません。

```text
app-deploy: test → build(api/app/migrator) → push → ms-<env>-migrate を実行（--wait）→ api/app を更新
```

- 移行ジョブ `ms-<env>-migrate`（[`migrate_job.tf`](migrate_job.tf)）は `MeasurementSystem.Migrator` を実行します。
  1. （初回のみ意味がある）緊急用 `admin` で Migrator ロールに `public` スキーマの USAGE/CREATE を付与
  2. `Database.MigrateAsync()`
  3. API の IAM ロールに DML（SELECT/INSERT/UPDATE/DELETE）だけを付与（`ALTER DEFAULT PRIVILEGES` 込み）
- ジョブが失敗した場合、アプリは更新されません。
- **マイグレーションは expand/contract で書いてください。** 移行中も旧リビジョンが動いています。列の削除やリネームは「新しい列を追加 → アプリを切り替える → 次のリリースで古い列を削除」の 2 段階に分けます。

マイグレーションの追加（.NET 8 SDK）:

```bash
cd MeasurementSystemAPI_Ver1.0.5.1
dotnet ef migrations add <Name> --project MeasurementSystem.Data --startup-project MeasurementSystem.Data
```

### 接続方式（Cloud SQL IAM データベース認証）

- API と Migrator は、Direct VPC egress で Cloud SQL の Private IP に直接接続します。**パスワードは使いません**。実行 SA の OAuth トークンをパスワードとして渡し、30 分ごとに更新します（`MeasurementSystem.Data/DatabaseConnection.cs`）。
- DB ユーザーは SA ごとの IAM ユーザーです（`ms-<env>-api@<project>.iam`、`ms-<env>-migrator@<project>.iam`）。DDL を持つのは Migrator だけです。
- `admin`（パスワードは Secret Manager の `<instance>-admin-password`）は、ブートストラップと緊急時専用です。読めるのは Migrator SA だけです。

### バックアップ / PITR

`db_backup_enabled = true`（prod）で、自動バックアップ（7 世代）と PITR（WAL 7 日保持）が有効になります。復元は Cloud SQL の「クローン（特定時点）」で別インスタンスに作成し、確認してから切り替えてください。

## 認証（IAP + Identity Platform + Firebase Hosting ログイン）

構成: **Browser → HTTPS LB → Cloud Armor（WAF）→ IAP →（未認証時）Firebase Hosting 公開ログイン → Identity Platform → IAP → Blazor → API**（IAP JWT 転送）。  
API / Blazor とも `allUsers` invoker は付与しません。公開ログインだけが IAP の外にあります。

Cloud Armor は `enable_iap_blazor=true` のとき Backend Service に付与されます（OWASP CRS 4.22 + IP レート制限）。dev は `cloud_armor_waf_preview=true`（ログのみ）、prod は遮断。

ドメイン・OAuth など切り替えたい値は **`.env`** に置く（`.env.example` をコピー）。`BLAZOR_DOMAIN` を変えればホスト名を切り替えられる。  
`scripts/with-env.sh` は `.env` の値を **`-var` で付与**するため、`envs/*.tfvars` より優先される。

```bash
cp .env.example .env   # BLAZOR_DOMAIN=enkazu97.uk など
./scripts/with-env.sh terraform plan  -var-file=envs/dev.tfvars
./scripts/with-env.sh terraform apply -var-file=envs/dev.tfvars
```

1. Identity Platform（dev / prod とも Email/Password 有効）  
   各ステージの GCP プロジェクトで `enable_identity_platform=true`。  
   SAML/OIDC は `-var='saml_providers=...'` / `oidc_providers` で追加。
2. 公開ログイン（Firebase Hosting）  
   `envs/dev.tfvars`（または `prod.tfvars`）に `enable_firebase_authui` / `firebase_authui_custom_domain` / `gcip_login_page_uri` を書く。  
   静的 UI はリポジトリの [`authui/`](../../authui/) から `firebase deploy --only hosting`。
3. IAP + LB（Blazor のみ）  
   `.env` で `ENABLE_IAP_BLAZOR=true` と OAuth Client を設定してから apply。  
   Cloudflare 等で `BLAZOR_DOMAIN` の A レコードを後述の LB IP に向ける（証明書発行までは **DNS only / 灰色クラウド**推奨）。
4. DNS を output `blazor_lb_ip` に向け、証明書発行を待つ。
5. output `iap_jwt_audience` を `.env` の `IAP_JWT_AUDIENCE_OVERRIDE` に入れて再 apply  
   （循環依存回避のため 2 回目 apply）

アプリ側: API は `x-goog-iap-jwt-assertion` を検証し `MUsers.LoginId` と email を紐付けます。Blazor はパスワードを収集せず、IAP JWT を API へ転送します。公開ログイン UI の詳細は [`authui/README.md`](../../authui/README.md)。

## Blazor 向け設定（`modules/blazor`）

| 項目 | 値 |
| --- | --- |
| モジュール | `iac/cloudrun/modules/blazor` |
| `session_affinity` | `true`（SignalR 回路） |
| `cpu_idle` | `false`（WebSocket 中も CPU 割当） |
| `timeout` | `3600s` |
| 既定リソース | CPU `2` / メモリ `2Gi` |
| probe | `/health` |

本番ではコールドスタート回避のため `envs/prod.tfvars` の `web_min_instances=1` を推奨します。

`deploy_cloud_run_web=true` のときは必ず `deploy_cloud_run=true` も指定します（`Api__BaseUrl` に API URL を渡すため）。

## 予算アラート（FinOps）

`billing_account_id` を渡すと、プロジェクト単位の月次予算を作成し、`alert_email` の Monitoring チャネルへ通知します。

```bash
terraform apply -var-file=envs/dev.tfvars \
  -var='billing_account_id=XXXXXX-XXXXXX-XXXXXX' \
  -var='monthly_budget_amount=15000'
```

- 実利用額: 50% / 90% / 100%
- 予測額: 100%
- `billing_account_id` が空のときは予算リソースを作らない
- apply 実行者に Billing Account の予算作成権限が必要
