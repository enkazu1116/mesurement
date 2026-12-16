# ADR-0005: API 結合テスト基盤の前提とローカルでの実行方法

- 状態: 採用
- 日付: 2026-12-15
- 関連: カタログ §4-10、§4-11。修正コミット `2a889c6`（`domain/plain-password` にマージ済み）

## 背景

`MeasurementSystemAPI.Tests` の PostgreSQL 結合テスト（Testcontainers）は、main の CI でも 2026-12-14 から全件失敗していた。原因は 3 つ重なっていた。

1. `PostgreSqlFixture` の `WithResourceMapping(string, string)` は、第 2 引数をコピー先ディレクトリとして扱う。そのためダンプが `/tmp/mss_db.dump/` の中に置かれ、`pg_restore` が失敗していた
2. シードが `DateTime.UtcNow`（Kind=UTC）を `timestamp without time zone` 列に書き、Npgsql 8 に拒否されていた
3. シードのログイン ID（`integration-worker` など）が `login_id varchar(10)` に収まらなかった

3 つを直した後も残った 26 件の失敗は、すべて古くなったテストの期待値だった（本番コードの不具合ではない）。

## 決定

- **ダンプ**: `/tmp/` にコピーし、`/tmp/mss_db_20261105.sql` を `pg_restore` する
- **シードの日時**: JST の `Kind=Unspecified` で作る
  - `Npgsql.EnableLegacyTimestampBehavior` スイッチは使わない。本番と挙動がずれるため
  - 監査時刻を JST にする決定（[ADR-0004](0004-domain-rules-2026-12-15.md) Q6）とも合わせた
- **テスト用ログイン ID**: 半角英数字 10 文字以内にそろえる（`itworker`、`itadmin`、`noprovuser`、`newworker` など）
- **監査列の期待値**: 本番は `insert_user` / `update_user` に、ログイン ID ではなく表示名（`ClaimTypes.Name`）を書く。テストは `TestAuthUsers.WorkerName` / `AdminName` と比べる
- **件数・一覧のアサーション**: 認証用にテストが投入したユーザーとロールを除いて数える
- **パスワード**: 保存値は BCrypt ハッシュなので、`PasswordHasher.Verify` で照合して確かめる

## ローカルでの実行方法

この開発機には .NET SDK がない（ランタイムのみ）。CI と同じ SDK コンテナで、Docker ソケットを渡して実行する。Git Bash から:

```bash
MSYS_NO_PATHCONV=1 docker run --rm \
  -v "$(pwd -W):/repo:ro" -v nuget-cache:/root/.nuget/packages \
  -v //var/run/docker.sock:/var/run/docker.sock \
  -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal \
  mcr.microsoft.com/dotnet/sdk:8.0 bash -c "
    mkdir /work && cd /repo &&
    tar --exclude='*/bin' --exclude='*/obj' --exclude='./authui/node_modules' -cf - . | tar -xf - -C /work &&
    cd /work &&
    dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests/MeasurementSystem.Domain.Tests.csproj -c Release &&
    dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/MeasurementSystemAPI.Tests.csproj -c Release"
```

- リポジトリは読み取り専用でマウントし、コンテナ内にコピーしてからビルドする。Windows 側の `bin/obj` を汚さないため
- `TESTCONTAINERS_HOST_OVERRIDE` がないと、コンテナの中から PostgreSQL コンテナに接続できない
- 品質ハーネス（`./scripts/harness.sh --mode ci`）を同じコンテナで動かすときの注意
  - 先に `apt-get install -y python3 procps` を実行する。SDK イメージには `python3` がない
  - 「Restore .NET local tools」は、SDK 8 だけのコンテナでは失敗する（CSharpier のツールパッケージを読めない）。後続のフォーマット確認も実行されない
  - GitHub Actions のランナーには新しい SDK も入っているので、CI では起きない
- main と統合したことで、テスト用の認証ユーザー・日時・ダンプの扱いは main 側（PR #3）の書き方にそろえた。ログイン ID だけは、ADR-0004 の「英数字のみ」に従い `itworker` / `itadmin` / `noprovuser` を残している

## 未解決

- 監査列に表示名を入れる今の挙動が、望ましい方針かは決めていない。I-1 `AuditStamp` と E-4 `OperatorName` を設計するときに決める
  - 表示名は変わりうるので、監査にはログイン ID か `UserId` を残すほうが追跡しやすい
- `edit-login-id-over-column-limit` は 500 を期待している。`LoginId` を導入したら 400 に変える
