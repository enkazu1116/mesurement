# ADR（Architecture Decision Records）

設計上の決定と、その理由・影響を残す場所。**次回作業を始めるときは、まずこのファイルの「現在地」を読む。**

## 現在地（2026-12-16 時点）

| 項目 | 状態 |
|---|---|
| 進めている作業 | ドメインプリミティブ・Read-Once オブジェクトの導入（[設計カタログ](../domain/domain-primitives-catalog.md) §5 の実装順序） |
| 完了 | 手順 1（`MeasurementSystem.Domain` の土台）、手順 2（`PlainPassword`）、API 結合テスト基盤の修復（全件成功） |
| 次の一手 | 手順 2b `StoredPassword`（E-3）→ 手順 3 エンティティ ID 群（A-1） |
| 統合レビュー | [ADR-0006](0006-integration-and-measurement-quality.md) で PR #1〜#6 の統合状況と、計測業務の検証を優先する案を記録。実装順の変更は未決定 |
| 未決定 | カタログ §6 の「残っている確認」列（寸法の上限値、整数 mm という解釈の確認、地下階の表し方、`site_status` の値一覧 など） |
| 作業環境 | ローカルに .NET SDK はない。ビルド・テストは Docker の SDK コンテナで行う（[ADR-0005](0005-integration-test-infrastructure.md)）。CI の品質ゲートは `scripts/harness.sh`（[HARNESS.md](../../HARNESS.md)） |

## 一覧

| # | タイトル | 状態 | 日付 |
|---|---|---|---|
| [0001](0001-domain-primitives-and-read-once.md) | ドメインプリミティブと Read-Once オブジェクトを導入する | 採用 | 2026-12-15 |
| [0002](0002-domain-project-placement.md) | Domain プロジェクトを API 配下に置き、Docker のビルドコンテキストを広げる | 採用 | 2026-12-15 |
| [0003](0003-plain-password.md) | 平文パスワードを Read-Once 型 `PlainPassword` で扱う | 採用 | 2026-12-15 |
| [0004](0004-domain-rules-2026-12-15.md) | 業務ルールの決定（寸法・ログイン ID・階・監査時刻・入力の自由度など） | 採用 | 2026-12-15 |
| [0005](0005-integration-test-infrastructure.md) | API 結合テスト基盤の前提とローカルでの実行方法 | 採用 | 2026-12-15 |
| [0006](0006-integration-and-measurement-quality.md) | WASM・BFF とドメイン層の統合時に計測業務の検証を優先する | 提案 | 2026-12-16 |

## 書き方

- 1 つの決定に 1 ファイル。ファイル名は `NNNN-短い英語名.md`
- 項目は「状態 / 背景 / 決定 / 理由 / 影響 / 未解決」。却下した案があれば「検討した案」に書く
- 決定を覆すときは元の ADR を書き換えず、新しい ADR を作って元の状態を「置き換え済み（→ NNNN）」にする
- 「現在地」の表は作業の区切りごとに更新する
