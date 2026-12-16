# ADR-0001: WebAPI のモジュラーモノリス方針（Vertical Slice ＋ 薄い Port）と事前ドメインモデリング

- **ステータス**: Proposed（未決事項の確認待ち）
- **日付**: 2026-12-14
- **対象**: `MeasurementSystemAPI_Ver1.0.5.1`（WebAPI / Data / 新設予定の Domain 層）
- **関連ドキュメント**:
  - [docs/phase2-remaining-tasks.md](../phase2-remaining-tasks.md)
  - [docs/phase2-work-notes.md](../phase2-work-notes.md)

---

## 1. 背景・コンテキスト

WebAPI を将来的な保守性・拡張性に向けて **モジュラーモノリス** へ移行したい。  
`MeasurementSystem.Data` ではすでに 21 テーブルの Entity と `IEntityTypeConfiguration<T>` が 5 つのドメイン（`Identity` / `Sites` / `Templates` / `Measurements` / `Shared`）に整理されており、Testcontainers（PostgreSQL）を用いた統合テスト（229 件）も整備されている。

一方で、現行の WebAPI 層（16 コントローラ）には以下の課題がある。

1. **プリミティブ強迫症によるバグ余地**  
   ID やコード、寸法、ファイル名がすべて `int` / `string` / `double?` で扱われており、実際に `TFloorPdfsController.cs` の `TFloorPdfs.Where(f => f.Id == floorId)` のように異なる ID を取り違えてもコンパイルエラーにならない。
2. **検証ロジックの散在・欠落**  
   パストラバーサル対策、郵便番号・コード値・寸法値（`NaN`/`Infinity`/負数）などの業務制約がコントローラごとに散在、または DB の文字数制限頼みになっている。
3. **機微情報の意図しない漏洩リスク**  
   IAP JWT、GCS の署名付き URL、アップロード生データなどが通常の `string` として引き回されており、構造化ログ（OpenTelemetry / NLog）や例外メッセージへの漏洩・意図しない再利用を防ぎにくい。

---

## 2. 検討した選択肢と採用理由

モジュラーモノリス内部のアーキテクチャとして以下を比較検討した。

| 案 | 概要 | 評価 |
|---|---|---|
| 全面ヘキサゴナル（ポート＆アダプター） | 全モジュールに Repository（Outbound Port）と Domain ⇔ EF Entity マッピング層を設ける | **不採用**。本システムはマスタ・CRUD 比率が高く、全テーブルを抽象化するとボイラープレートが激増し EF Core の強み（`Select` 射影・JOIN）を活かしにくい。また実 DB 統合テストがすでにあるため、DB モック目的の抽象化の恩恵が薄い。 |
| **案1: Vertical Slice ＋ 薄い Port** | 各モジュール内をユースケース単位（縦割り）で構成し、DB は EF Core を直接利用。**外部 I/O（GCS・Identity Platform 等）のみ Port（Interface）で抽象化**する | **採用（ベースライン）**。コード量が最小で変更範囲が閉じやすく、既存コントローラからの段階的移行および Testcontainers 統合テストと最も相性が良い。 |
| 案2: モジュール別ハイブリッド | CRUD 系は案1、複雑化するコア領域（`Measurements` の排他制御や `Identity` の外部連携）だけリッチなドメイン層／ヘキサゴナルにする | **将来の発展先として許容**。案1から自然に進化させられる。 |
| 案3: 軽量レイヤード ＋ CQRS | 各モジュールを `Application` / `Infrastructure` に分け、Read/Write を分離する | ファイル数が増えやすく、現行規模では案1より重い。 |

---

## 3. 決定事項

### 3.1 リファクタリング前の前提手順

Vertical Slice へのリファクタリングを実施する前に、以下の 2 点を満たすことを必須とする。

1. **Test（完了）**: 既存の統合テスト基盤（PostgreSQL / Testcontainers）により退行検知できる状態。
2. **Modeling（本 ADR の主対象）**: *Secure by Design* の原則に基づき、**ドメインプリミティブ（Domain Primitives）** と **Read-Once オブジェクト（Read-Once Objects）** でこのシステムのドメインをコードで表現し、単体テストで不変条件を保証する。

### 3.2 プロジェクト構成と依存方向

外部パッケージ依存ゼロの純粋なクラスライブラリ `MeasurementSystem.Domain` を新設する。

```mermaid
flowchart LR
    API["MeasurementSystemAPI<br/>(Vertical Slices / Ports)"]
    DATA["MeasurementSystem.Data<br/>(EF Core / Migrations)"]
    DOM["MeasurementSystem.Domain<br/>(依存ゼロ: Primitives / ReadOnce / Models)"]
    TEST_D["MeasurementSystem.Domain.Tests<br/>(xUnit 単体テスト)"]
    TEST_A["MeasurementSystemAPI.Tests<br/>(既存 229件 統合テスト)"]

    API --> DOM
    API --> DATA
    TEST_D --> DOM
    TEST_A --> API
    TEST_A --> DATA
```

### 3.3 EF Core（`MeasurementSystem.Data`）との段階的統合方針

既存の DB スキーマ・21 本のマイグレーション・229 件の統合テストを壊さず安全に進めるため、2 段階で導入する。

1. **フェーズ 1（Modeling）**: `MeasurementSystem.Domain` と `MeasurementSystem.Domain.Tests` を新設し、ドメインプリミティブ・Read-Once・ドメインモデル・単体テストを完成させる。`MeasurementSystem.Data` の Entity は変更しない。
2. **フェーズ 2（Vertical Slice 移行）**: API 境界（Request / Slice / Port）からドメイン型を採用し、永続化層との変換（マッパーまたは必要に応じて EF Core `ValueConverter`）をモジュール単位で段階導入する。特に `docs/phase2-remaining-tasks.md` の「② 認証整理（`Identity`）」「④ ストレージ改修（`Measurements` / `Sites`）」のタイミングで触る領域から切り出す。

### 3.4 モジュール間参照ルール（モジュラーモノリス規約）

- **書き込み**: 必ず対象モジュール経由で行う。
- **読み取り（JOIN）**: 現状 `MCustomersController` が `MAssignments` を参照、`MFloorPlansController` が `MWindowNumbers` と `TWindowDetails` / `TWindowPlacements` を JOIN している。Vertical Slice 移行時に「`Contracts` の Query I/F 経由」または「参照専用（`AsNoTracking`）の Read のみ横断許可」のどちらかに統一し、可能であればアーキテクチャテスト（`NetArchTest` 等）で機械的に強制する。

---

## 4. ドメインモデリング詳細設計

### 4.1 Read-Once オブジェクトの設計と適用基準

Read-Once オブジェクトは「2 回目の読み取りで例外を送出する」強い制約を持つため、以下の基準で使い分ける。

- **Read-Once にするもの**: 1 回消費されるべき秘密情報・一時クレデンシャル・生入力（IAP JWT 生文字列、GCS 署名付き URL、アップロード生バイナリ / Base64 画像など）。
- **マスク付きドメインプリミティブにするもの**: 複数回参照するがログ出力時は隠したい PII（`EmailAddress`, `PhoneNumber` など → `ToString()` のみマスクする）。

#### 基底クラス設計（`MeasurementSystem.Domain/Shared/ReadOnce/ReadOnce.cs`）
- `Interlocked.Exchange` によるスレッドセーフな 1 回限りの `Consume()`（2 回目以降は `InvalidOperationException`）。
- 消費時に内部参照を `null` 化して早期 GC 対象にする。
- `ToString()` は常に `"[REDACTED]"` を返す。
- `System.Text.Json` のカスタム `JsonConverter` でシリアライズを禁止（`NotSupportedException`）し、API レスポンスや構造化ログへの誤出力を防止する。

### 4.2 ドメイン別モデル・プリミティブカタログ

#### Shared（`MeasurementSystem.Domain/Shared/`）
| 型名 | 役割 | 不変条件・制約 |
|---|---|---|
| `ReadOnce<T>` | Read-Once 基底 | 1 回消費・スレッドセーフ・`ToString()` マスク・JSON 出力禁止 |
| `DomainValidationException` | 共通検証例外 | API 層で `400 Bad Request` / `ProblemDetails` に変換 |
| `OperatorName` | 監査操作者名 | 必須、トリム後 1〜32 文字、制御文字禁止 |
| `SafeFileName` | ファイル名 | 必須、1〜255 文字、`/`, `\`, `..`, NUL・制御文字禁止 |
| `StorageObjectKey` | GCS オブジェクトキー | 必須、先頭 `/` 禁止、`..` セグメント禁止、1〜1024 文字 |
| `AuditMetadata` | 作成/更新メタデータ | `InsertUser`, `InsertAt`, `UpdateUser`, `UpdateAt` |
| `PostalCode` | 郵便番号 | ハイフン除去後 7 桁数字（`^\d{7}$`） |
| `PhoneNumber` | 電話番号 | 1〜32 文字、`[0-9+\-() ]` のみ、`ToString()` マスク |
| `Address` | 住所（複合値オブジェクト） | `PostalCode?`, `Prefecture?`(≤32), `Municipality?`(≤64), `StreetAddress?`(≤100), `BuildingName?`(≤64) |
| `WindowTypeCode` | 窓種別 (`window_type`) | `0`(引き違い) / `1`(FIX) / `2`(ドア) / `3`(すべり出し) |
| `ExistenceCode` | 有無 (`existence`) | `0`(有) / `1`(無) |
| `QuantityCode` | 量 (`quantity`) | `0`(少) / `1`(普) / `2`(多) |
| `SiteStatusCode` | 現場ステータス (`status`) | `1`(未着工) / `2`(着工中) / `3`(完工) |
| `OpeningDirectionCode` | 吊元 (`direction`) | `1`(右吊元 R) / `2`(左吊元 L) |

#### Identity（`MeasurementSystem.Domain/Identity/`）
- **Strongly-Typed ID**: `UserId`, `RoleId`, `AssignmentId`（`readonly record struct`、`Value > 0`）
- **Primitives**: `LoginId`（1〜10 文字、空白・制御文字禁止）, `UserDisplayName`（1〜100 文字）, `EmailAddress`（形式検証・小文字正規化・最大 254 文字・`ToString()` マスク）, `ExternalUid`（必須・最大 128 文字）, `RoleName`（`ROLE_WORKER` / `ROLE_MANAGER`）
- **Read-Once**: `IapJwtAssertion : ReadOnce<string>`（JWT の 3 セグメント形式検証＋1 回のみ消費）

#### Sites（`MeasurementSystem.Domain/Sites/`）
- **Strongly-Typed ID**: `CustomerId`, `SiteId`, `BuildingId`, `FloorId`, `FloorPdfId`, `RoomId`, `FloorPlanId`, `WindowNumberId`
- **Primitives**: `CustomerCode` / `SiteCode`（1〜32 文字）, `CustomerName` / `SiteName`（1〜100 文字）, `BuildingName`（1〜64 文字）, `FloorNumber`, `RoomNumber`, `FloorPlanName`（1〜32 文字）, `WallNumber`（1〜4）, `GridCell`（`Row >= 1`, `Col >= 1`）, `PositionNumber`（`>= 1`）, `WindowNumberValue`（`>= 1`）
- **Read-Once**: `SignedStorageUrl : ReadOnce<Uri>`（`https` 検証＋1 回消費）, `UploadedPdfPayload : ReadOnce<byte[]>`（サイズ上限・`%PDF-` ヘッダ検証＋1 回消費）

#### Templates（`MeasurementSystem.Domain/Templates/`）
- **Strongly-Typed ID**: `FloorPlanTemplateId`, `WindowNumberTemplateId`
- **Primitives**: `FloorPlanTemplateName`（1〜32 文字）。座標・壁面・配置は `Sites` / `Measurements` と同じ `WallNumber`, `GridCell`, `PositionNumber`, `WindowNumberValue`, `WindowEdgePlacement` を共有する。

#### Measurements（`MeasurementSystem.Domain/Measurements/`）
- **Strongly-Typed ID**: `WindowDetailId`, `WindowPhotoId`, `WindowPlacementId`
- **Primitives**:
  - `NonNegativeMillimeter`: `double` ラッパー（`NaN`/`Infinity` 禁止、`0 <= v <= 100_000`）
  - `OffsetMillimeter`: `double` ラッパー（`NaN`/`Infinity` 禁止、負値許容）
  - `SashManufacturerName`（1〜32 文字）, `WindowModelNumber`（制御文字禁止）
  - `WindowEdgePlacement`: `(GridCell Cell, WallNumber EdgeType, PositionNumber PositionIndex)`
  - `PhotoProcessingStatus`: `Pending` / `Ready` / `Failed`（Eventarc 画像 Worker を見据えた状態型）
- **構造化ドメインモデル**: 70 項目以上ある `TWindowDetail` をフラットな羅列ではなく意味のある値オブジェクト群（`WindowBasicSpec`, `WindowSectionMeasurements`, `InternalFrameMeasurements`, `ExternalFrameMeasurements`, `WindowEnvironmentConditions`）に整理し、将来の「項目単位の楽観的排他（PATCH + base 値 + version）」をドメイン層で表現できるようにする。
- **Read-Once**: `UploadedPhotoPayload : ReadOnce<string>`（または `byte[]`、サイズ上限検証＋1 回消費）

---

## 5. 検証計画

1. **ドメイン単体テスト（新規）**
   ```powershell
   dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests/MeasurementSystem.Domain.Tests.csproj
   ```
   - 全ドメインプリミティブの正常系・境界値・不正値（null / 空 / 長さ超過 / 制御文字 / `NaN` / `Infinity` / 負数 / パストラバーサル）
   - 型付き ID の不変性・等価性・`<= 0` 拒否
   - `ReadOnce<T>` 派生クラスの 1 回目成功・2 回目例外・並列スレッド安全性・`ToString()` マスク・JSON シリアライズ拒否
2. **既存ソリューションのビルドと既存テストの退行確認**
   ```powershell
   dotnet build MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.sln
   dotnet test MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI.Tests/MeasurementSystemAPI.Tests.csproj
   ```
   ※ ローカルに .NET SDK がない環境では `mcr.microsoft.com/dotnet/sdk:8.0` コンテナで実行する（`docs/phase2-work-notes.md` 参照）。

---

## 6. 未決事項（Open Questions）

実装着手前に以下の 3 点を確定させ、本 ADR のステータスを `Accepted` に更新する。

1. **ID 型の採用範囲**: 主要エンティティ約 15 種すべてに Strongly-Typed ID を導入するか（`TFloorPlanDisabledCell` 等の子行専用テーブルは `GridCell` 値オブジェクト扱い）。
2. **寸法値（`TWindowDetail`）の粒度**: まずは `NonNegativeMillimeter`（0 以上）と `OffsetMillimeter`（負値許容）の 2 種に分類し、必要に応じて個別制約を追加する方針でよいか。
3. **旧認証（`Password` / `LoginId`）の扱い**: ② 認証整理で廃止予定の `Password` 用の `RawPassword`（Read-Once）も暫定で含めるか、それとも IAP / Identity Platform 中心（`IapJwtAssertion`, `ExternalUid`, `EmailAddress`）に絞るか。

---

## 7. 別環境での引き継ぎガイド

別環境で本タスクを再開する際は、以下の順で進める。

1. 本 ADR（`docs/adr/0001-modular-monolith-vertical-slice-and-domain-modeling.md`）と `docs/phase2-remaining-tasks.md` を読む。
2. セクション 6「未決事項」の 3 点を確定させ、本 ADR のステータスを `Accepted` に更新する。
3. `MeasurementSystem.Domain` と `MeasurementSystem.Domain.Tests` をソリューションへ追加し、セクション 4 のモデルとセクション 5 の単体テストを実装・検証する。
4. 完了後、モジュラーモノリス（Vertical Slice ＋ 薄い Port）への移行をモジュール単位（推奨順：`Identity` または `Measurements`）で進める。
