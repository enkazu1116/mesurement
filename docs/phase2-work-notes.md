# クラウドネイティブ化 第2弾 作業メモ

計画: ① DB → ② 認証整理 → ③ API 契約（OpenAPI）→ ④ ストレージ（署名付き URL / Eventarc）
このメモには、作業中に起きた問題・判断・未検証事項を残す。

---

## ① DB：EF Core Migrations + Cloud Run Jobs + IAM DB 認証 + PITR（ブランチ `feature/db-ef-migrations`）

### 実施内容
- `MeasurementSystem.Data`（DbContext / Entity / Configurations / Migrations / マスタシード）を新設。`ModelsOut/` を削除。Entity と `IEntityTypeConfiguration<T>` は 5 ドメイン（`Identity` / `Sites` / `Templates` / `Measurements` / `Shared`）に整理。
- テーブル単位の初期マイグレーション（21 ファイル、`CreateMRole` 〜 `CreateTWindowPlacementTemplate`）を生成。マスタ（m_role / m_code / m_sash_manufacturer）は `HasData` でシード。
- `MeasurementSystem.Migrator`（Cloud Run Job 用）：bootstrap GRANT → MigrateAsync → アプリ用ロールへ DML 付与。
- テストの DB 作成を dump の restore から `MigrateAsync()` に変更。`mss_db_20261105.sql` と `Sql/20260427_*.sql` を削除。
- IaC：IAM DB 認証フラグ、IAM DB ユーザー（api / migrator）、PITR（WAL 7 日・7 世代）、`ms-<env>-migrate` ジョブ、migrator SA。
  パスワード入り接続文字列の Secret と `member` ユーザーを廃止（`admin` は緊急用として残す）。
- Cloud Build：migrator イメージの build/push、デプロイ前のジョブ実行（`--wait`）、SHA タグでのデプロイ。

### 発生した問題と対処

| # | 問題 | 対処 |
|---|---|---|
| 1 | ローカルに .NET SDK が入っていない（ランタイムのみ） | 公式 `mcr.microsoft.com/dotnet/sdk:8.0` コンテナでビルド・テスト・`dotnet ef` を実行した |
| 2 | API の `Program.cs` が **Shift-JIS（CP932）** で保存されている（他の .cs は UTF-8） | エンコーディングを保ったまま編集した。UTF-8 への統一は別途検討（下記「要対応」） |
| 3 | ローカルの `postgres:16` イメージに別プロジェクト由来と思われる `POSTGRES_USER=PHWING480000` / `POSTGRES_DB=KENKAN` が埋め込まれていた | 検証用コンテナでは `POSTGRES_USER` を明示して起動した。Testcontainers は自前で env を設定するので影響なし |
| 4 | **main の統合テストはもともと壊れていた**（dump のリソースマッピングが不正で `pg_restore` が失敗、224 件中 190 件失敗） | マイグレーションでスキーマを作るように変えたことで解消。その結果、下記 5・6 の隠れていたバグが表面化した |
| 5 | テストの初期データが `DateTimeKind.Utc` の日時を `timestamp without time zone` 列に書いて Npgsql に拒否される | `TestAuthUsers` の日時を `Unspecified` に変更 |
| 6 | テスト用ログイン ID（`integration-worker` 18 文字）が `m_user.login_id varchar(10)` に収まらない | `it-worker` / `it-admin` に短縮。**本番スキーマの login_id も 10 文字なので、メールアドレスは入らない** → ②で `email` 列を追加する |
| 7 | 旧 DB の `t_window_detail.id` が別テーブルのシーケンス `t_window_number_id_seq` を流用していた（マイグレーションが失敗） | 他テーブルと同じ identity 列に変更（新規 DB のみなので影響なし） |
| 8 | 窓配置 2 テーブルの FK が EF の規約で `ON DELETE CASCADE` になった（旧 SQL は NO ACTION） | 制約名と NO ACTION を明示して旧 SQL に合わせた |
| 9 | `HasData` で ID を明示投入すると identity の採番位置が進まず、最初の INSERT が ID 重複になる | `CreateMRole` / `CreateMSashManufacturer` マイグレーションの末尾で `setval` を実行するようにした |
| 10 | `NpgsqlDataSource` をホストごとに作ると、テストで EF の内部サービスプロバイダが 20 個を超えて例外になる | DataSource は IAM 認証時だけ使い、ローカル / テストは接続文字列を渡すようにした |
| 11 | Migrator のトップレベル `Program` が、`InternalsVisibleTo` 経由でテストから見え、API の `Program` と衝突した | Migrator のエントリポイントを明示クラス（`MigratorEntryPoint`）にした |
| 12 | マスタシードにより InMemory でもロール 1 = 作業者になり、「ロール 1 = 管理者」を前提にした IAP E2E テストが失敗（今回の変更による退行） | `ApiWebApplicationFactory` の管理者ロールを 2（ROLE_MANAGER）に修正。9 件すべて成功 |
| 13 | `terraform init` を Windows で実行したら `.terraform.lock.hcl` に Windows 用ハッシュが追加された | 意図しない変更なので元に戻した |
| 14 | `git fetch origin` が認証エラー（origin.cursor.com） | SkiaSharp の履歴確認は、ローカルにある `origin/main` の参照で行った（最新でない可能性あり） |

### 計画からの変更（判断メモ）
- **Cloud SQL Auth Proxy サイドカーは使わない**ことにした。代わりに Direct VPC egress で Private IP に直接つなぎ、実行 SA の OAuth トークンをパスワードとして渡す（`DatabaseConnection.cs`、30 分ごとに更新）。
  - 理由 1：Migrator は「admin（パスワード）で初回 GRANT」と「IAM ユーザーで移行」の 2 種類の認証が必要で、Proxy の `--auto-iam-authn` と両立させにくい。
  - 理由 2：ジョブではサイドカーの Proxy を止めないとタスクが終わらない問題を避けられる。
  - 接続は `SslMode=Require`（暗号化のみ、証明書は検証しない。VPC 内の Private IP なので許容）。
- `iac/cicd` は変更不要だった（デプロイ SA が `run.developer` とプロジェクト単位の `serviceAccountUser` を持っており、ジョブの更新・実行と migrator SA での実行ができる）。

### テスト結果
- 229 件中 **221 件成功 / 8 件失敗**（main は 224 件中 34 件しか通っていなかった）。
- 残り 8 件は main で実行すらされていなかったテストの期待値の問題で、今回の変更とは無関係：
  - `UserApiTests`（6 件）、`RoleApiTests.GetRoles_returns_active_roles_with_display_names`：認証用のテストユーザー / ロール（ID 9001/9002）が一覧に混ざり、件数や並びの期待値とずれる。
  - `CustomerApiTests.GetCustomers_worker_returns_only_assigned_customers`：作業者の担当現場の割り当てがなく、404 になる。
  - ユーザー関連は②（認証整理）で書き直すので、そのときに合わせて直す予定。
- 旧 dump とマイグレーションで作ったスキーマを比較：21 テーブルの列定義はすべて一致。差分は identity 化、FK インデックスの追加、窓配置 FK（旧 SQL どおり）、`__EFMigrationsHistory` のみ。
- Migrator を空の DB に 2 回実行：1 回目で適用、2 回目は「up to date」で成功（冪等）。アプリ用ロールには DML だけが付き、DDL は付かないことを確認した。
- API / Migrator の Docker イメージのビルドに成功。`terraform validate` も成功。

### 未検証（GCP 上で確認が必要）
- `terraform plan/apply`（dev）。特に IAM DB ユーザーの作成と、DB フラグ変更に伴うインスタンスの再起動。
- 本物の Cloud SQL での IAM 認証接続と、bootstrap の `GRANT USAGE, CREATE ON SCHEMA public` が `admin` で実行できるか（`public` の所有者が `cloudsqlsuperuser` である前提）。
- Cloud Build の `run-migrations` ステップ（ジョブの初回作成は Terraform が `:dev` タグのイメージで行うので、**先に migrator イメージを push しておく必要がある**）。

### 要対応（ユーザー判断）
- `mss_db_20261105.sql` は作業ツリーから消したが、**git の履歴には残っている**（`m_user` を含む実データ）。履歴から完全に消すには `git filter-repo` と force push が必要。
- `Program.cs` など Shift-JIS のファイルを UTF-8 に統一するかどうか。
