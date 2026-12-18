# ADR-0006: 計測ドメインの独立とサブドメイン整理

- 状態: 採用
- 日付: 2026-12-16
- 関連: [ADR-0001](0001-domain-primitives-and-read-once.md), [ADR-0002](0002-domain-project-placement.md), [ADR-0004](0004-domain-rules-2026-12-15.md)

## 背景

レビュー指摘として「計測ドメインが UI（Blazor）や他サブドメインの責務と混在しており独立していない」ことが挙がった。
ドメインエキスパートからの直接ヒアリングが困難な状況であるため、建築開口部・サッシ採寸業務における一般的なドメイン概念（3点採寸・枠高/内部高/外部高・上下チリ・歪み許容差・間取りグリッド・物件階層・証跡ストレージ）を適用し、明確なサブドメイン境界を定義する。

## 決定

### 1. サブドメイン分類（Core / Supporting / Generic）

`MeasurementSystem.Domain`（外部パッケージ依存ゼロの純粋 .NET 8 クラスライブラリ）を以下の 6 名前空間に整理し、**API と Blazor WASM クライアントの両方から参照**できるようにする。

| サブドメイン | 種別 | 名前空間 | 主な責務・モデル |
|---|---|---|---|
| **計測（Window Measurement）** | **Core Domain** | `MeasurementSystem.Domain.Measurement` | `Millimeters`, `LaserDistance`, `DimensionTriplet`, `FrameClearance`, `HeightMeasurementCalculator`, `WindowMeasurementValidator` |
| **間取り・開口配置（FloorPlan）** | Supporting | `MeasurementSystem.Domain.FloorPlan` | `GridCell`, `WallEdge`, `OpeningPlacement` |
| **現場・物件階層（SiteManagement）** | Supporting | `MeasurementSystem.Domain.SiteManagement` | `PostalCode`, `HierarchyNumber` |
| **認証・権限（Identity）** | Generic | `MeasurementSystem.Domain.Identity` | `PlainPassword`（Read-Once）, `LoginId`, `UserRole` |
| **図面・写真証跡（DocumentStorage）** | Generic | `MeasurementSystem.Domain.DocumentStorage` | `StorageObjectKey`（パストラバーサル防止） |
| **共有カーネル（SharedKernel）** | Shared | `MeasurementSystem.Domain.Common` | `EntityId<TSelf>` 識別子群, `CompletionProgress`, `DomainValidationException`, `ValueAlreadyConsumedException` |

### 2. サブドメイン間の依存関係（Context Map）

```mermaid
flowchart TD
    UI["MeasurementApp.Client (Blazor WASM)"] --> Core["Measurement (Core Domain)"]
    UI --> FP["FloorPlan (Supporting)"]
    UI --> SM["SiteManagement (Supporting)"]
    API["MeasurementSystemAPI"] --> Core
    API --> FP
    API --> SM
    API --> ID["Identity (Generic)"]
    API --> DS["DocumentStorage (Generic)"]
    Core --> SK["Common (SharedKernel)"]
    FP --> SK
    SM --> SK
    ID --> SK
    DS --> SK
```

- 各サブドメインは `Common`（SharedKernel）のみに依存し、**サブドメイン間の直接循環依存を持たない**（`NetArchTest` で継続検証する）。
- Core Domain である `Measurement` は ASP.NET Core / EF Core / Radzen / Blazor のいずれにも依存しない。

### 3. UI からの業務ロジック切り離しとバグ修正

従来 `WindowMeasurementList.AutoCalculation.cs` 内に埋め込まれていた高さ・チリ自動計算と整合性チェックを `HeightMeasurementCalculator` / `WindowMeasurementValidator` へ抽出した。この過程で、既存コードに潜んでいた 6 件の計算バグ（外部高計算時のフラグ取り違え、NC1 逆算条件の常に偽となる式、NC2 計算結果の未代入、`calcNH1` のコピーミス等）を修正した。

## 影響

- `MeasurementApp.Client.csproj` が `MeasurementSystem.Domain.csproj` を参照する。
- `MeasurementApp.Server/Dockerfile` および `iac/cloudbuild/app-ci.yaml` / `app-deploy.yaml` の Blazor イメージビルドコンテキストをリポジトリルートへ広げ、`MeasurementSystem.Domain` を含めてビルドできるようにする。
- `MeasurementSystem.Domain.Tests` に Core Domain / 各サブドメインの単体テストおよびサブドメイン境界アーキテクチャテストを追加する。
