# クラウドネイティブ化 第2弾 残タスク

問題の経緯や判断の理由は [phase2-work-notes.md](phase2-work-notes.md) を参照。
計画の順序：① DB（このブランチ）→ ② 認証整理 → ③ API 契約（OpenAPI）→ ④ ストレージ（署名付き URL / Eventarc）

## ① DB：マージ前後に必要な作業

### GCP 上での確認（未実施）
- [ ] 初回 `terraform apply` の**前に** migrator イメージを push しておく（`mesurement-system-migrator:<env>`）。`ms-<env>-migrate` ジョブの作成にイメージが必要なため。
- [ ] dev で `terraform plan` を確認する。特に次の 2 点：
  - `cloudsql.iam_authentication` フラグの追加でインスタンスが再起動されること
  - IAM DB ユーザー（api / migrator）が作成されること
- [ ] dev で `terraform apply` → Cloud Build のデプロイを流し、`run-migrations` ステップが成功することを確認する。
- [ ] bootstrap の `GRANT USAGE, CREATE ON SCHEMA public TO <migrator>` が `admin` で実行できることを確認する（`public` の所有者が `cloudsqlsuperuser` である前提）。
- [ ] API が IAM 認証で接続し、`/health` が 200 を返すことを確認する。
- [ ] prod の `terraform plan` で、PITR（WAL 7 日）・7 世代バックアップ・削除保護が入っていることを確認する。

### テスト
- [ ] 統合テストで失敗している 8 件を直す（main では実行すらされていなかったテスト）。
  - `UserApiTests`（6 件）と `RoleApiTests.GetRoles_returns_active_roles_with_display_names`：認証用のテストユーザー / ロール（ID 9001/9002）が一覧に混ざり、期待値とずれる。→ ②でユーザー関連を書き直すときに合わせて直す。
  - `CustomerApiTests.GetCustomers_worker_returns_only_assigned_customers`：作業者に担当現場が割り当てられておらず 404 になる。
- [ ] GitHub Actions / Cloud Build 上で Testcontainers が動くことを確認する（ローカルでは SDK コンテナに Docker ソケットを渡して確認済み）。

### ユーザー判断
- [ ] `mss_db_20261105.sql`（`m_user` を含む実データ）が **git の履歴に残っている**。消すなら `git filter-repo` と force push が必要（共同作業者の clone にも影響する）。
- [ ] API の `Program.cs` など Shift-JIS（CP932）のファイルを UTF-8 に統一するか。

## ② 認証整理（未着手）
- [ ] `m_user` に `email`（unique）と `external_uid` を追加し、`password` を削除する。**`login_id` は varchar(10) なのでメールアドレスは入らない。**
- [ ] 旧認証のコードを削除する（`JwtService`、`UserService`、`AuthController`、`AppSettings`、`PasswordHasher`、BCrypt / JwtBearer の参照）。
- [ ] `IapJwtValidator`：gcip なしの JWT を拒否し、Password / Google 以外のプロバイダを拒否する。
- [ ] `AppUserAuthenticator`：メールが未検証なら拒否する。
- [ ] `EfAppUserDirectory`：`external_uid` で照合し、未リンクのときは検証済みメールの完全一致でだけリンクする（ローカル部一致と全件読み込みをやめる）。
- [ ] ユーザー登録：Identity Platform にアカウントを作成し、パスワード設定メールを送る。再送と無効化の API も用意する。
- [ ] Identity Platform：SAML / OIDC を削除し、サーバー側で自己登録を禁止する（`disabled_user_signup`）。
- [ ] Blazor：ユーザー画面のパスワード欄を削除し、`/me` で表示名とロールを取る。

## ③ API 契約（未着手）
- [ ] OpenAPI（`openapi/v1.json`）をビルド時に生成してコミットし、CI で差分を検査する。
- [ ] `MeasurementSystem.ApiClient`（NSwag）でクライアントを生成し、Blazor の手書き DTO を置き換える。
- [ ] 認証ヘッダーの付与を `DelegatingHandler` に移し、`ApiClient.ApplyBearer()` を削除する。
- [ ] `Constants.cs` の `static class PdfProxyController` を `UiConstants` に改名する。

## ④ ストレージ（未着手）
- [ ] PDF：署名付き PUT URL での直接アップロード（`upload-url` / `complete`）。`PdfProxyController` と multipart のアップロードを削除する。
- [ ] API の SA に自分自身への `roles/iam.serviceAccountTokenCreator` を付与する（**今の IaC では署名付き URL の発行に必要な権限が不足している**）。バケットの CORS も設定する。
- [ ] 窓写真：アップロード用バケット → Eventarc → 画像 Worker（SkiaSharp・EXIF 補正）で非同期にリサイズする。`t_window_photo.status` を追加する。

## ⑤ 運用基盤：カナリア・障害検知・問い合わせ追跡（ブランチ `feature/canary-observability`）
経緯は [phase2-work-notes.md](phase2-work-notes.md) の⑤を参照。

### GCP 上での確認（未実施）
- [ ] dev の `terraform plan` で、監視の `moved`（`api_* → *["api"]`）が **destroy/create ではなく移動**になっていること。
- [ ] Blazor の OTel サイドカー追加後、`ms-dev-app` が起動し、Cloud Trace に `measurement-app` のスパンが出ること。
- [ ] dev で Cloud Build のデプロイを流し、カナリア（10% → 50% → 昇格）が通ること。わざと 500 を返すイメージで自動ロールバックとアラート（Canary Rollback）を確認する。
- [ ] `gcloud run services update --container=... --no-traffic --tag=canary` がマルチコンテナのサービスで動くこと。
- [ ] OTLP で送ったログが `resource.type="cloud_run_revision"` で入るか確認する。入らない場合は、ERROR ログのアラートと runbook のクエリを直す。
- [ ] 外形監視（prod）：Monitoring のサービスエージェント（`service-<番号>@gcp-sa-monitoring-notification`）に invoker を付けられること、/health が 3 リージョンから成功すること。
- [ ] 画面に問い合わせ番号が出て、Trace Explorer で `ms.inquiry_id` から Blazor → API → SQL がつながって見えること（[runbook](runbooks/inquiry-tracing.md)）。

### ユーザー判断
- [ ] カナリアの割合・待ち時間・閾値（既定 10%→50%、各 300 秒、5xx 5%、API P95 3 秒）。dev は短くするか。
- [ ] 通知先をメールのままにするか（Slack 等）。
- [ ] Blazor の Collector サイドカーの CPU（既定 1 vCPU・常時割当）。prod は min 1 インスタンスなので費用が増える。

## 将来の改善候補（今回のスコープ外）
- [ ] 窓詳細の同時編集：項目単位の楽観的排他（PATCH ＋ base 値、`version` 列）。
- [ ] モジュラーモノリス / ヘキサゴナルアーキテクチャへの移行（`MeasurementSystem.Data` の分離はその第一歩）。
