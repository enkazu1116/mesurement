# ドメインプリミティブ・Read-Once オブジェクト設計カタログ

採寸システム（MeasurementSystemAPI / MeasurementApp.Server）の `int` / `string` / `double?` を、
意味と不変条件を持つ型へ一つずつ置き換えるための設計カタログ。

- 対象: `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystemAPI`（API）と `MeasurementApp_BlazorServer/MeasurementApp.Server`（Blazor）
- 根拠: `Models/Database/*.cs`、各 Controller、`RowDefinitions.cs`、入力ダイアログ、DB ダンプ `mss_db_20261105.sql` の列定義
- 状態: 設計案。§5 の手順 1〜2（土台と `PlainPassword`）は実装済み。§6 の回答（2026-12-15）を反映した
- 決定の記録: [docs/adr/](../adr/README.md)（次回作業はここの「現在地」から始める）
- 「要確認」はまだ仕様が決まっていない項目

---

## 0. 共通設計規約

| 規約 | 内容 | 理由 |
|---|---|---|
| 型の種類 | 原則 `sealed record`（参照型）。値は `init` のみで不変 | `readonly struct` は `default(T)` で不変条件を迂回できるため |
| 生成 | private コンストラクタ ＋ `Create(...)`（不正なら `DomainValidationException`）と `TryCreate(raw, out value, out error)` | 境界（Controller / DTO 変換）で例外かエラー表示かを選べるように。結果型は作らず .NET 標準の Try パターンにした |
| 正規化 | 生成時に Trim・全角→半角・ハイフン除去などを済ませる | 比較・永続化の揺れをなくす |
| 不変条件の置き場所 | 型の中だけ。Controller / Razor に同じチェックを書かない | 現状は同じ判定が複数箇所に重複している（§4） |
| `ToString()` | 表示用の値を返す。機密値はマスク | ログへの誤出力防止 |
| 永続化 | EF Core `ValueConverter` で既存列にマップ。**DB スキーマは変更しない** | 既存データ・移行 SQL への影響を避ける |
| 一意性 | 「ログイン ID の重複禁止」などはプリミティブではなくリポジトリ／ドメインサービスの責務 | 単一値だけでは判定できない |
| 配置 | クラスライブラリ `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain`（net8.0、外部パッケージなし）。単体テストは `MeasurementSystem.Domain.Tests` | 現状は API だけが参照する。Blazor から参照するときに、リポジトリ直下への移動と Docker コンテキストの変更を改めて検討する |

```csharp
// ドメインプリミティブの雛形
public sealed record PostalCode
{
    public string Value { get; }                       // 正規化済み 7 桁
    private PostalCode(string value) => Value = value;

    public static PostalCode Create(string? raw) =>
        TryCreate(raw, out var v, out var error) ? v! : throw new DomainValidationException(error!);

    public static bool TryCreate(string? raw, out PostalCode? value, out string? error)
    {
        var digits = Normalize(raw);                    // 全角→半角、ハイフン除去
        if (digits is not { Length: 7 } || !digits.All(char.IsAsciiDigit))
        { value = null; error = "郵便番号は7桁の数字で入力してください。"; return false; }
        value = new PostalCode(digits); error = null; return true;
    }

    public string ToDisplay() => $"{Value[..3]}-{Value[3..]}";
    public override string ToString() => ToDisplay();
}
```

---

## 1. 全体マップ

| # | 型 | 分類 | 置き換える現状 | 優先度 |
|---|---|---|---|---|
| A-1 | `CustomerId` ほかエンティティ ID 群 | 識別子 | `int Id` / `int xxxId` | 高 |
| B-1 | `BuildingNumber` | 階層内番号 | `MBuilding.BuildingNumber` | 中 |
| B-2 | `FloorNumber` | 階層内番号 | `MFloor.FloorNumber` | 中 |
| B-3 | `RoomNumber` | 階層内番号 | `MRoom.RoomNumber` | 中 |
| B-4 | `WindowNumber` | 階層内番号 | `MWindowNumber.WindowNumber` | 中 |
| C-1 | `CustomerName` / `SiteName` | 名称 | `Name` string | 高 |
| C-2 | `BuildingName` | 名称 | `BuildingName` string? | 中 |
| C-3 | `FloorPlanName` / `FloorPlanTemplateName` | 名称 | string | 低 |
| C-4 | `PersonName` | 名称 | `RepresentativeName` / `ManagerName` / `MUser.Name` | 低 |
| C-5 | `CustomerCode` / `SiteCode` | コード | `Code` string? | 低 |
| D-1 | `PostalCode` | 住所 | `PostalCode` string? | 高 |
| D-2 | `Prefecture` | 住所 | `Prefectures` string? | 中 |
| D-3 | `Address`（複合） | 住所 | 顧客・現場に重複する住所 5 列 | 中 |
| D-4 | `PhoneNumber` | 連絡先 | `PhoneNumber` string? | 中 |
| E-1 | `LoginId` | ユーザー | `LoginId` string | 高 |
| E-2 | `Role` | ユーザー | `"ROLE_MANAGER"` / `"管理者"` 文字列 | 高 |
| E-3 | `StoredPassword` | ユーザー | `MUser.Password` string | 高 |
| E-4 | `OperatorName` | 監査 | `InsertUser` / `UpdateUser` string | 中 |
| E-5 | `ExternalSubject` / `EmailAddress` | 外部 ID | `IapExternalIdentity` の string | 低 |
| F-1 | `GridCell` | 間取り | `CellRow`/`CellCol`、`RowNumber`/`ColNumber` | 高 |
| F-2 | `Edge` | 間取り | `WallNumber` / `EdgeType` / `LineType`（同じ概念に 3 つの名前） | 高 |
| F-3 | `PositionIndex` | 間取り | `PositionIndex` / `PositionNumber` | 高 |
| F-4 | `WindowPlacement`（複合） | 間取り | `NormalizePlacement` の手続き | 高 |
| F-5 | `EntrancePosition`（複合） | 間取り | `WallNumber` + `EntrancePositionNumber` | 中 |
| G-1 | `Millimeters` | 採寸 | `double?` の寸法 50 列以上 | 最高 |
| G-2 | `LaserDistance` | 採寸 | レーザー値の `*= 1000` | 高 |
| G-3 | `MeasurementPoint` | 採寸 | `RowDef.Property` の文字列＋リフレクション | 高 |
| G-4 | `WidthTriple` / `HeightTriple`（複合） | 採寸 | `W1..W3`、`H1..H3`、`NW/NH/GW/GH 1..3` | 中 |
| G-5 | `WindowType` | 採寸 | `WindowType1..3` string | 中 |
| G-6 | `OpeningDirection` | 採寸 | `Direction` string | 中 |
| G-7 | `ModelNumber` / `Remarks` | 採寸 | string? | 低 |
| G-8 | `SashManufacturerName` | 採寸 | `Manufacturer` string? | 低 |
| H-1 | `StoredPdfFileName` | ファイル | `floor_{id}_{ts}.pdf` の組み立て | 中 |
| H-2 | `OriginalFileName` | ファイル | `OriginalFilename` string? | 中 |
| H-3 | `PhotoFileName` | ファイル | `{ts}_{user}_{guid}` の組み立て | 中 |
| H-4 | `StorageObjectKey` | ファイル | `"floor-pdfs/..."`、`"WindowPhotos/..."` | 中 |
| I-1 | `AuditStamp`（複合） | 監査 | `InsertUser`+`InsertDateTime` ほか | 中 |
| I-2 | `CompletionProgress` | 状態 | `CompleteNum` / `WindowNum` と判定式 | 低 |
| I-3 | `SiteStatus` | 状態 | `SiteStatus` string?（varchar 32）＋ `Complete` | 要確認 |
| RO-1 | `PlainPassword` | **Read-Once** | `LoginViewModel.Password` ほか | 最高 |
| RO-2 | `UploadedPdf` | **Read-Once** | `IFormFile` | 高 |
| RO-3 | `PhotoUpload` | **Read-Once** | `WindowPhotoViewModel.Image`（Base64） | 高 |
| RO-4 | `ConfigSecret` | **Read-Once** | 起動時に読む署名鍵・接続文字列 | 中 |
| S-1 | `IapAssertion` | 機密値（Read-Once 不適） | `IapAssertionStore.Assertion` | 中 |

---

## 2. ドメインプリミティブ カード

### A. 識別子

#### A-1 エンティティ ID 群
- **型**: `CustomerId`, `SiteId`, `BuildingId`, `FloorId`, `RoomId`, `FloorPlanId`, `WindowId`, `FloorPlanTemplateId`, `WindowTemplateId`, `UserId`, `RoleId`, `WindowPhotoId`, `FloorPdfId`
- **現状**: すべて `int`。例: `TFloorPdfsController.UploadPdf(IFormFile file, int floorId, ...)`、`WindowPhotoViewModel.WindowNumberId`。ID の取り違えをコンパイラが検出できない。
- **不変条件**: `Value > 0`（DB の serial）
- **命名**: `MWindowNumber` は実体としては「窓」なので ID は `WindowId` とする。`WindowNumber` は B-4 の「窓番号」と区別する。
- **実装メモ**: 13 種類あるので、共通の抽象 `EntityId<TSelf>` かソースジェネレーターで生成する。永続化は `int` 列にそのまま変換。

### B. 階層内の番号

親の中での並び順を表す番号。挿入時に後続をずらす運用がある（`MRoomsController.InsertRoomBefore` で `room.RoomNumber += 1`）ので、`Next()` / `Shift(+1)` を型の操作として持たせる。

| 型 | 列 | 不変条件 | 要確認 |
|---|---|---|---|
| B-1 `BuildingNumber` | `m_building.building_number` | ≥ 1 | 上限の有無 |
| B-2 `FloorNumber` | `m_floor.floor_number` | ≥ 0（**決定**: 負数は使わない。0 階はありうる） | 地下階をどう表すか（負数以外の方法） |
| B-3 `RoomNumber` | `m_room.room_number` | ≥ 1 | 表示が「101」形式（階×100＋連番）なのか単純連番なのか |
| B-4 `WindowNumber` | `m_window_number.window_number` | ≥ 1 | 一意の範囲は部屋か間取りか |

### C. 名称・コード

DB の列長を上限とする。生成時に Trim し、空白だけの値は「未入力」とする。

| 型 | 列（DB 長） | 必須 | 現状のチェック |
|---|---|---|---|
| C-1 `CustomerName` | `m_customer.name` (100) | 必須 | Controller で「顧客名が指定されていません。」 |
| C-1 `SiteName` | `m_site.name` (100) | 必須 | Controller で「現場名が指定されていません。」 |
| C-2 `BuildingName` | `m_building.building_name` (64) | 任意（**要確認**） | エンティティは null 許容だが、API の一部経路で「棟名が指定されていません。」 |
| C-3 `FloorPlanName` | `m_floor_plan.name` (32) | 必須 | なし |
| C-3 `FloorPlanTemplateName` | `m_floor_plan_template.floor_plan_template_name` (32) | 必須 | なし |
| C-4 `PersonName` | `representative_name` / `manager_name` / `m_user.name` (100) | 任意 | DTO の `MaxLength(100)` のみ |
| C-5 `CustomerCode` / `SiteCode` | `code` (32) | 任意 | なし。**書式（桁数・英数字）は要確認** |

### D. 住所・連絡先

#### D-1 `PostalCode`
- **列**: `postal_code varchar(7)`（顧客・現場）
- **不変条件**: 半角数字 7 桁
- **正規化**: 全角→半角、`-` / `－` / 空白を除去。保存は `1234567`、表示は `123-4567`（雛形は §0）

#### D-2 `Prefecture`
- **列**: `prefectures varchar(32)`
- **不変条件**: 47 都道府県のいずれか（列挙型＋表示名）
- **要確認**: 既存データに「東京」「東京都」のような揺れがあるか。あれば移行時のマッピング表が要る

#### D-3 `Address`（複合値オブジェクト）
- **構成**: `PostalCode?` + `Prefecture?` + `Municipality`(64) + `StreetAddress`(32) + `AddressBuildingName`(64)
- **ねらい**: `MCustomer` と `MSite` の同じ 5 列をまとめる。EF Core の Owned Type でマップする
- **注意**: `street_address` は 32 文字しかない。番地＋号で足りるか**要確認**

#### D-4 `PhoneNumber`
- **列**: `phone_number varchar(32)`
- **不変条件**: 数字とハイフンのみ、数字 10〜11 桁（**桁数は要確認**: 内線や海外番号を許すか）
- **正規化**: 全角→半角。ハイフンは入力どおり残すか除くか**要確認**

### E. ユーザー・権限・監査

#### E-1 `LoginId`
- **列**: `m_user.login_id varchar(10)`
- **不変条件**: 必須、1〜10 文字、半角英数字のみ（**決定**）
- **移行時の注意**: 既存のテストデータに `new-worker`、`long-login-id` のようなハイフン入りの ID がある。本番データに英数字以外の ID がないか、導入前に確認する
- **見つかった問題**: `CreateUserDto.LoginId` は `MaxLength(100)` なので、11 文字以上は DTO 検証を通って DB で失敗する（§4-1）
- **一意性**: 削除フラグなしの中での重複禁止はリポジトリ側で判定（`AddUser` の `Any(...)`）

#### E-2 `Role`
- **値**: `Manager`（DB `ROLE_MANAGER` / 表示「管理者」）、`Worker`（DB `ROLE_WORKER` / 表示「作業者」）
- **現状**: `MUsersController.AddUser` は「管理者」以外を黙って `ROLE_WORKER` にする。`MRolesController` は DB 名→表示名を三項演算子で変換。`AppUserLink` のコメントには「admin / worker」とあり、表記が 3 通りある
- **設計**: `Role.FromDbName` / `Role.FromDisplayName` / `ToDbName()` / `ToDisplayName()`。未知の値は例外にする（黙って Worker にしない）

#### E-3 `StoredPassword`（保存済みパスワード）
- **列**: `m_user.password varchar(100)`
- **2 つの状態**: `BcryptHash`（`$2` で始まる）と `LegacyPlaintext`（移行前の平文）
- **振る舞い**: `Verify(PlainPassword)`（RO-1 を消費）、`NeedsRehash`（平文なら true）
- **ねらい**: 今は `PasswordHasher.Verify` の中に隠れている「平文も通す」互換挙動を型で明示し、移行が終わったら `LegacyPlaintext` を消せるようにする

#### E-4 `OperatorName`（操作者名）
- **列**: `insert_user` / `update_user varchar(32)`
- **不変条件**: 1〜32 文字
- **現状**: 写真アップロードで `model.InsertUser ??= "guest"`。ファイル名用には `char.IsLetterOrDigit` で 32 文字に切り詰めている
- **設計**: `OperatorName.Guest` を定数で持つ。ファイル名用の安全な文字列は `ToFileNameSafe()` で返す

#### E-5 `ExternalSubject` / `EmailAddress`
- `IapExternalIdentity.Subject`（必須・空不可）と `Email`（形式検証。`EmailVerified` と組で扱う）
- `IapSignInProviderKind` はすでに列挙型なので変更不要

### F. 間取りグリッド・窓配置

間取りは 5×5 のグリッドで、窓は外周の辺に置かれる（`Math.Clamp(cellRow, 1, 5)` が根拠）。

#### F-1 `GridCell`
- **構成**: `Row`、`Col`（いずれも 1〜`FloorPlanGrid.Size`。`Size = 5`）
- **現状**: `TWindowPlacement.CellRow/CellCol`、`TFloorPlanDisabledCell.RowNumber/ColNumber` で列名が違う
- **振る舞い**: `IsOnEdge(Edge)`、使えないセル（DisabledCell）の集合に入れられる

#### F-2 `Edge`（辺）
- **値**: `Top = 1`（上）、`Right = 2`（右）、`Bottom = 3`（下）、`Left = 4`（左）
- **現状**: 同じ概念が `WallNumber` / `EdgeType` / `LineType` の 3 つの名前で使われ、範囲外は `Math.Clamp(edgeType, 1, 4)` で黙って丸めている
- **設計**: 列挙型。範囲外の値は生成時にエラーにする（丸めは旧データ変換の層でだけ行う）

#### F-3 `PositionIndex`
- **不変条件**: 1〜`FloorPlanGrid.Size`
- **現状**: `PositionIndex` と `PositionNumber` の 2 つの名前。`Math.Max(positionIndex, 1)` で下限だけ丸めている

#### F-4 `WindowPlacement`（複合）
- **構成**: `Edge` + `PositionIndex` → `GridCell` を導出
- **導出規則**（`MWindowNumberController.NormalizePlacement` の switch 文を型に移す）:

  | Edge | Row | Col |
  |---|---|---|
  | Top | 1 | position |
  | Right | position | 5 |
  | Bottom | 5 | position |
  | Left | position | 1 |

- **ファクトリ**: `WindowPlacement.OnEdge(Edge, PositionIndex)`
- **旧データ変換**: `EdgeType → LineType → WallNumber → 1` の順に値を拾うフォールバックは腐敗防止層（`LegacyPlacementMapper`）に隔離し、プリミティブには入れない
- **重複の解消**: 同じロジックが `MWindowNumberController`、`MWindowNumberTemplatesController`、`MFloorPlansController`、`MFloorPlanTemplatesController` の 4 か所にある

#### F-5 `EntrancePosition`（複合）
- **構成**: `Edge`（`MFloorPlan.WallNumber`）+ `PositionIndex`（`EntrancePositionNumber`）
- **要確認**: `MFloorPlan.WallNumber` が「入口のある壁」を表しているか（`MRoomsController` はテンプレートがないとき両方 1 を入れている）

### G. 採寸

#### G-1 `Millimeters`（長さ） ★最重要
- **現状**: `TWindowDetail` の `double?` 50 列以上（W/H/NW/NH/GW/GH/ND/チリ/ダキ/WM ほか）。単位は型に表れていない
- **不変条件**:
  - 有限値（`NaN` / `Infinity` は不可）
  - 符号: 負の値がありうる（**決定**）。幅・高さのように負になりえない寸法だけ別型（`PositiveMillimeters` など）で 0 以上に制限するかは実装時に検討
  - 精度: 「10mm 以内のはず」（**回答**）。小数部は不要で、整数 mm で持てば足りる、という意味に解釈している。実装前にこの解釈を確認する
  - 上限: **要確認**（例: 10,000 mm。誤入力の検出用）
- **振る舞い**: 比較、`+` / `-`、`ToDisplay()`（例: `"1,234.5"`）
- **未入力**: `Millimeters?`（null = 未採寸）。0 と未入力を区別する

#### G-2 `LaserDistance`（レーザー距離計の値）
- **単位**: メートル
- **振る舞い**: `ToMillimeters()`（×1000 と G-1 の精度で丸め）
- **現状**: 「レーザー距離計はm単位なので、mm単位に変換」＋ `retValue *= 1000` が入力ダイアログ 7 ファイルと `WindowMeasurementList.razor` の計 8 か所に重複している

#### G-3 `MeasurementPoint`（採寸項目）
- **値**: `W1..W3`, `H1..H3`, `NW1..NW3`, `NH1..NH3`, `GW1..GW3`, `GH1..GH3`, `NK`, `ND1-1..ND4-2`, `NC1..NC4`, `GC1..GC4`, `GD1..GD4`, `WM`
- **現状**: `RowDef.Property` に `nameof(WindowDetail.W1)` などの文字列を持たせ、`typeof(WindowDetailDto).GetProperty(propertyName)` で値を入れている（リフレクション）
- **設計**: 列挙型＋メタデータ（グループ・図面種別 front/side/top・レーザー測定可否・表示ラベル）。`WindowMeasurement` 側に `Set(MeasurementPoint, Millimeters?)` を持たせ、リフレクションをなくす
- **ついでに見つかった問題**: `ND4-1` / `ND4-2` のラベルが「左額縁」になっている。「右」の誤記でほぼ確定（§4-6、§6 Q9）

#### G-4 `WidthTriple` / `HeightTriple`（複合）
- **構成**: 幅系は 上・中・下（`W1..W3`、`NW1..3`、`GW1..3`）、高さ系は 左・中・右（`H1..H3`、`NH1..3`、`GH1..3`）
- **振る舞い**: 3 点から製作寸法を決める業務規則はない（**決定**）。値をまとめて持つだけにし、`Min()` などの計算は加えない

#### G-5 `WindowType`（窓種）
- **値**: `H` 引き違い、`SP` すべり出し、`F` FIX、`D` ドア、`WD` 親子ドア／両開きドア（`WindowTypeSelectDialog.razor`）
- **列**: `window_type1..3 varchar`（長さ制限なし）
- **決定**: 自由入力を許す。選択肢の 5 種は「既知の値」として列挙するが、それ以外の文字列も受け付ける（空白除去と長さ上限だけ守る）

#### G-6 `OpeningDirection`（開き勝手）
- **値**: `R` 右吊元、`L` 左吊元（定義:「外観から見た丁番位置」）
- **要確認**: 引き違いなど開き勝手がない窓種のときは null にするか

#### G-7 `ModelNumber`（符号）/ `Remarks`（備考）
- 列に長さ制限がない。上限を決めて型で守る（**要確認**: 例 符号 50 文字、備考 1,000 文字）

#### G-8 `SashManufacturerName`
- **列**: `t_window_detail.manufacturer varchar(32)`、マスタ `m_sash_manufacturer.name varchar(32)`
- **決定**: マスタにない名前の自由入力を許す。マスタ ID 参照には変えず、32 文字以内の文字列として扱う

### H. ファイル・ストレージ

| 型 | 規則 | 現状 |
|---|---|---|
| H-1 `StoredPdfFileName` | `floor_{FloorId}_{yyyyMMdd_HHmmss_fff}.pdf`。`For(FloorId, DateTimeOffset)` でだけ生成 | `TFloorPdfsController.UploadPdf` 内で文字列を組み立て |
| H-2 `OriginalFileName` | 255 文字以内。パス区切りと制御文字を除去。表示専用でストレージのキーには使わない | 受け取った値をそのまま保存（null なら `""`） |
| H-3 `PhotoFileName` | `{yyyyMMddHHmmssfff}_{OperatorName.ToFileNameSafe()}_{Guid:N}`。原寸（1000px・品質 85）と縮小（160px・品質 80, `_small`）の 2 種を作る | `WindowPhotolController.AddWindowPhoto` 内で組み立て |
| H-4 `StorageObjectKey` | `floor-pdfs/{StoredPdfFileName}`、`WindowPhotos/{WindowId}/{PhotoFileName}[_small].jpg`。`..` や先頭 `/` を拒否 | 文字列補間 |

### I. 監査・状態

#### I-1 `AuditStamp`（複合）
- **構成**: `OperatorName` + 時刻
- **見つかった問題**: 同じ処理の中で `DateTime.UtcNow`（ファイル名）と `DateTime.Now`（DB の監査列）が混ざっている（§4-4）
- **決定**: 監査列は JST で保存する
- **注意**: Cloud Run のタイムゾーンは UTC で、iac・Dockerfile のどちらにも `TZ` の指定がない。そのため本番の `DateTime.Now` は今も UTC を返しているはず。`AuditStamp` は `TimeProvider` から UTC を取り、`Asia/Tokyo` に明示的に変換して作る

#### I-2 `CompletionProgress`
- **構成**: 完了数 `Completed`、全数 `Total`（`Completed ≤ Total`）
- **振る舞い**: `IsComplete => Total > 0 && Completed >= Total`（今は `RoomMasterDialog.razor` にある式）、`ToDisplay() => "3/5"`

#### I-3 `SiteStatus`
- **列**: `m_site.site_status varchar(32)` と `m_site.complete bool`
- **回答（推定を含む）**:
  - `complete`: 計測の確認担当者が、すべての計測を確認し終えた状態
  - `site_status`: すべての部屋・階層で確認が取れたら「完了」になる、現場全体の進捗
- **設計の方向**: `SiteStatus` は列挙型（値の一覧は既存データから洗い出す）。部屋・階層の確認状況から導出できるなら、保存値ではなく I-2 `CompletionProgress` から計算することも検討する

---

## 3. Read-Once オブジェクト

**定義**: 値を 1 回だけ取り出せ、2 回目は `InvalidOperationException` を投げる機密値。
`ToString()` はマスク（`"****"`）、JSON シリアライズは例外、等価比較は提供しない。
ログ・例外メッセージ・デバッガ表示に平文が残る事故と、同じ秘密の使い回しを防ぐ。

```csharp
public sealed class PlainPassword
{
    private string? _value;
    private PlainPassword(string value) => _value = value;

    public static PlainPassword Create(string? raw)
    {
        // 不変条件: 必須、長さ（下限は要確認）、UTF-8 で 72 バイト以下（BCrypt の上限）
        ...
        return new PlainPassword(raw);
    }

    public string Consume()
    {
        var v = Interlocked.Exchange(ref _value, null);
        return v ?? throw new InvalidOperationException("PlainPassword は既に読み出されています。");
    }

    public override string ToString() => "****";
}
```

#### RO-1 `PlainPassword` ★最優先
- **入口**: `LoginViewModel.Password`、`CreateUserDto.Password`、`EditUserDto.NewPassword`
- **消費する所**: `StoredPassword.Verify(...)` または `PasswordHasher.Hash(...)` の 1 回だけ
- **不変条件**:
  - 必須
  - 新しいパスワード（`ForNewPassword`）: 8 文字以上（**決定**）、UTF-8 で 72 バイト以下（BCrypt は 72 バイトより後ろを無視するため、それを超えると後半の違いが照合で区別されない）
  - 照合用の入力（`ForVerification`）: 最小文字数も 72 バイト制限もかけない（既存ユーザーを締め出さないため）。1,024 文字を上限にする
- **実装**: `MeasurementSystem.Domain/Identity/PlainPassword.cs`。DTO の `MinLength` は削除し、規則は型にだけ置いた。Blazor の DTO は入力欄で早めに知らせるため、同じ 8 文字を `MinLength` に設定している
- **DTO での扱い**: DTO の `string` は受け取りにだけ使い、Controller の入口ですぐ `PlainPassword` に変えて DTO 側の参照を捨てる

#### RO-2 `UploadedPdf`
- **入口**: `TFloorPdfsController.UploadPdf` の `IFormFile`
- **消費**: `OpenRead()` で 1 回だけストリームを返し、ストレージへアップロードする
- **不変条件**:
  - サイズ: 1 バイト以上、`PdfSettings:PdfMaxMB` 以下
  - 中身: 先頭が `%PDF-`（**現状は拡張子 `.pdf` しか見ていない**。§4-3）
- **組で生成するもの**: `OriginalFileName`（H-2）

#### RO-3 `PhotoUpload`
- **入口**: `WindowPhotoViewModel.Image`（data URL または Base64 文字列）
- **消費**: `DecodeOnce()` でバイト列を 1 回だけ返し、内部の参照を捨てる（大きな文字列を早く解放するため）
- **不変条件**: 空でない、Base64 として正しい、デコード後のサイズが上限以下（**上限は要確認**）、`SKBitmap.Decode` で読める

#### RO-4 `ConfigSecret`
- **対象**: 起動時に読む署名鍵や DB パスワード（Secret Manager や環境変数から読むもの）
- **消費**: DI 登録時に 1 回だけ読み、オプションクラスへ渡す
- **関連**: `Services/JwtService.cs` は `"your_secret_key_here"` を直書きしているが、どこからも参照されていない。削除候補（§4-5）

#### S-1 `IapAssertion`（機密値。Read-Once にはしない）
- **理由**: Blazor の `IapAssertionStore` は回線（circuit）ごとに JWT を保持し、`ApiClient` が API 呼び出しのたびに `x-goog-iap-jwt-assertion` ヘッダーへ付け直す。何度も読むのが正しい使い方なので、Read-Once の「1 回だけ」とは合わない
- **代わりの設計**: `SensitiveValue<T>` とする。`ToString()` はマスク、シリアライズ禁止、値は `Reveal()` という明示的なメソッドでだけ取り出す
- **ついでに**: ヘッダー名の定数が `IapAssertionStore.HeaderName`（Blazor）と `IapJwtValidator.AssertionHeaderName`（API）に重複している。共有 Domain／Contracts に寄せる

---

## 4. カタログ作成中に見つかった既存コードの問題

プリミティブを導入すると直る、または導入時に仕様を決める必要がある問題。

| # | 問題 | 場所 | 関係する型 |
|---|---|---|---|
| 4-1 | `LoginId` は DTO で `MaxLength(100)`、DB は `varchar(10)`。11 文字以上は DTO 検証を通って DB 保存時に失敗する | `Models/Dto/UserDto.cs`、`m_user.login_id` | E-1 |
| 4-2 | パスワード最小長が作成時 4、変更時 6 で食い違っている → **8 文字に統一済み** | `CreateUserDto` / `EditUserDto` | RO-1 |
| 4-3 | PDF アップロードが拡張子しか確認しておらず、中身が PDF かを見ていない | `TFloorPdfsController.UploadPdf` | RO-2 |
| 4-4 | 監査時刻が `DateTime.Now`、ファイル名が `DateTime.UtcNow` で混在。Cloud Run（UTC）とローカル（JST）で監査列の値がずれる。監査列は JST と決定済み | 各 Controller | I-1 |
| 4-5 | 未使用の `JwtService` に秘密鍵が直書きされている | `Services/JwtService.cs` | RO-4 |
| 4-6 | `ND4-1` / `ND4-2` の表示ラベルが「左額縁」で、`ND3` と同じになっている（「右」の誤記の可能性） | `Models/RowDefinitions.cs` | G-3 |
| 4-7 | 辺の範囲外の値を `Math.Clamp` で黙って丸めている。不正データが通ってしまう | 窓番号系 Controller 4 つ | F-2, F-4 |
| 4-8 | 権限名の未知の値を黙って `ROLE_WORKER` にする | `MUsersController.AddUser` | E-2 |
| 4-9 | 編集 API の結合テスト `edit-password` が、新しいパスワードを平文のまま保存していることを期待している（API はハッシュ化して保存する）→ **ハッシュ照合で確かめる形に修正済み** | `UserApiTests.cs` | RO-1 |
| 4-10 | 結合テストのフィクスチャがダンプを `/tmp/mss_db.dump/` ディレクトリの中に置いてしまい、`pg_restore` が全テストで失敗していた（main の CI も 2026-12-14 から失敗）。`WithResourceMapping(string, string)` が第 2 引数をディレクトリとして扱うため → **コピー先を `/tmp/` に修正済み** | `PostgreSqlFixture.cs` | （テスト基盤） |
| 4-11 | 4-10 を直した後も、結合テストのシードで 2 つの問題が残っていて、未修正: ① `DateTime.UtcNow`（Kind=UTC）を `timestamp without time zone` 列に書いて Npgsql 8 に拒否される ② テスト用ログイン ID（`integration-worker` など）が `login_id varchar(10)` に収まらない。→ **修正済み**（コミット `2a889c6`、[ADR-0005](../adr/0005-integration-test-infrastructure.md)）。シードは JST の `Kind=Unspecified`、テスト用ログイン ID は英数字 10 文字以内にした | `ApiWebApplicationFactory.cs`、`TestAuthUsers.cs` ほか | I-1, E-1 |

---

## 5. 実装順序（一つずつ）

依存の少ないものから順に、1 型＝1 PR を目安に進める。各ステップは「型＋単体テスト → ValueConverter → 境界 1 か所の置き換え」の 3 段階。

1. ✅ **土台**: `MeasurementSystem.Domain` プロジェクト、`DomainValidationException`、`ValueAlreadyConsumedException`、`NotSerializableJsonConverter<T>`、テストプロジェクト、Docker／CI の対応
2. ✅ **RO-1 `PlainPassword`**: `PasswordHasher`、`MUsersController`（追加・編集）、`UserService` を置き換え。E-3 `StoredPassword` は次に回した
2b. **E-3 `StoredPassword`**: 平文互換の照合を型で明示する
3. **A-1 エンティティ ID 群**: 後続のすべての型が参照する
4. **F-2 → F-3 → F-1 → F-4**: 4 か所の重複ロジックを 1 つにまとめる
5. **G-1 → G-2 → G-3**: 採寸の中心。G-1 の精度・範囲の仕様決めが前提
6. **E-1 / E-2**: ログイン ID と権限
7. **D-1 → D-2 → D-4 → D-3**: 住所・連絡先
8. **RO-2 / RO-3 / H 群**: アップロード系
9. 残り（C 群、B 群、I 群、G-4〜G-8）

---

## 6. 要確認事項と回答

2026-12-15 にユーザーから回答を得た。

| # | 質問 | 回答 | 影響する型 | 残っている確認 |
|---|---|---|---|---|
| Q1 | 寸法の精度と上限値は？ | 精度は「10mm 以内のはず」 | G-1, G-2 | 整数 mm で持てば足りるという解釈でよいか。上限値 |
| Q2 | チリ・ダキ・ずれ量に負の値はありうるか？ | ありうる | G-1 | — |
| Q3 | パスワードの最小長は？ | 8 文字 | RO-1 | —（実装済み） |
| Q4 | ログイン ID に使える文字は？ | 英数字のみ | E-1 | 既存データに英数字以外の ID がないか |
| Q5 | 地下階・部屋番号の表し方は？ | 地下階は負数で表さない。0 階はありうる | B-2, B-3 | 地下階の表し方。部屋番号の形式 |
| Q6 | 監査時刻は JST と UTC のどちらか？ | JST | I-1 | — |
| Q7 | `site_status` と `complete` の関係は？ | `complete` は確認担当者が全計測を確認し終えた状態。`site_status` は全部屋・全階層で確認が取れたら「完了」になる進捗（推定） | I-3 | `site_status` の値の一覧（既存データから洗い出す） |
| Q8 | 窓種・メーカーの自由入力を許すか？ | 許す | G-5, G-8 | — |
| Q9 | `ND4-1` / `ND4-2` は「右額縁」か？ | おそらくそう | G-3 | ラベル修正は G-3 の実装時に行う |
| Q10 | 幅・高さ 3 点から製作寸法を決める業務規則は？ | ない | G-4 | — |
