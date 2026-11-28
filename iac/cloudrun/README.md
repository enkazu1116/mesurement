# Cloud Run（API + Blazor）

`iac/cloudrun` は Measurement System API と Blazor Server を Cloud Run に載せるスタックです。

## 前提

1. `iac/bootstrap` で tfstate GCS（CMEK）を作成済み
2. Artifact Registry へイメージを push 済み
   - API: `…/<project_id>-images/<project_id>:<env>`
   - Blazor: `…/<project_id>-images/<project_id>-app:<env>`

## Apply

```bash
cd iac/cloudrun

terraform init -backend-config="bucket=${PROJECT_ID}-tfstate"

# 基盤のみ（SA / AR / Cloud SQL / GCS / Monitoring）。イメージ push 前。
terraform apply \
  -var="project_id=$PROJECT_ID" \
  -var='environment=dev' \
  -var='alert_email=ops@example.com'

# イメージ push 後に Cloud Run を作成
terraform apply \
  -var="project_id=$PROJECT_ID" \
  -var='environment=dev' \
  -var='alert_email=ops@example.com' \
  -var='deploy_cloud_run=true' \
  -var='deploy_cloud_run_web=true'
```

Blazor UI は IAP 有効時は output `blazor_https_url`、無効時は `app_base_url`（`https://…run.app/MeasurementSystem`）を開きます。

## 認証（IAP + Identity Platform）

構成: **Browser → HTTPS LB + IAP（Identity Platform）→ Blazor → API**（IAP JWT 転送）。API / Blazor とも `allUsers` invoker は付与しません。

1. Identity Platform（既定で Email/Password 有効）  
   `-var='enable_identity_platform=true'`  
   SAML/OIDC は `-var='saml_providers=...'` / `oidc_providers` で追加。
2. IAP + LB（Blazor のみ）  
   ```bash
   terraform apply ... \
     -var='enable_iap_blazor=true' \
     -var='blazor_domain=app.example.com' \
     -var='iap_oauth_client_id=...' \
     -var='iap_oauth_client_secret=...'
   ```
3. DNS を output `blazor_lb_ip` に向け、証明書発行を待つ。
4. output `iap_jwt_audience` を API へ注入（循環依存回避のため 2 回目 apply）  
   `-var="iap_jwt_audience_override=$(terraform output -raw iap_jwt_audience)"`

アプリ側: API は `x-goog-iap-jwt-assertion` を検証し `MUsers.LoginId` と email を紐付けます。Blazor はパスワードを収集せず、IAP JWT を API へ転送します。

## Blazor 向け設定（`modules/blazor`）

| 項目 | 値 |
| --- | --- |
| モジュール | `iac/cloudrun/modules/blazor` |
| `session_affinity` | `true`（SignalR 回路） |
| `cpu_idle` | `false`（WebSocket 中も CPU 割当） |
| `timeout` | `3600s` |
| 既定リソース | CPU `2` / メモリ `2Gi` |
| probe | `/health` |

本番ではコールドスタート回避のため `-var='web_min_instances=1'` を推奨します。

`deploy_cloud_run_web=true` のときは必ず `deploy_cloud_run=true` も指定します（`Api__BaseUrl` に API URL を渡すため）。
