# MeasurementSystem Auth UI（Firebase Hosting）

IAP + Identity Platform（GCIP）向けの公開ログイン画面です。  
**Google OAuth** と **Email / Password** を提供します（SAML は使いません）。

## 構成

```text
Browser → app ドメイン（LB + IAP）
       → 未認証時 → authui（Firebase Hosting）
       → Google / Email-Password（Identity Platform）
       → 再び IAP → Blazor
```

公式どおり `firebase` + `firebaseui` + `gcip-iap` を使用します。

## 開発・デプロイ

```bash
cd authui
npm install
npm run build

# Hosting へ公開（アカウント: kazuki.endo.favoreng@gmail.com）
# firebase deploy --only hosting
# または REST / CI 経由で public/ をアップロード
```

公開 URL 例: `https://mesurement-system-authui.web.app/`

`gcip_login_page_uri` には **apiKey クエリ必須**:

```text
https://mesurement-system-authui.web.app/?apiKey=AIzaSyAWAZoQ5aFvsTXy5Zw9wPXJgiANq2ZU_hQ
```

## Google OAuth（Web クライアント必須）

**IAP 用 OAuth クライアントは使わない。** IAP クライアントには `__/auth/handler` を付けられず `redirect_uri_mismatch` になる。

1. [Google Auth Platform → Clients](https://console.cloud.google.com/auth/clients?project=mesurement-system) で **Web application** を作成（アカウント: `kazuki.endo.favoreng@gmail.com`）
2. Authorized redirect URIs:
   - `https://mesurement-system.firebaseapp.com/__/auth/handler`
   - `https://mesurement-system-authui.web.app/__/auth/handler`
   - （独自ドメイン時）`https://auth.mesurement-system.enkazu97.uk/__/auth/handler`
3. `.env` の `GOOGLE_IDP_CLIENT_ID` / `GOOGLE_IDP_CLIENT_SECRET` をその Web クライアントに差し替え（`IAP_OAUTH_*` はそのまま）
4. `./scripts/with-env.sh terraform apply -var-file=envs/dev.tfvars` で Identity Platform Google IdP を更新
