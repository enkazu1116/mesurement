# ADR-0002: Domain プロジェクトを API 配下に置き、Docker のビルドコンテキストを広げる

- 状態: 採用
- 日付: 2026-12-15

## 背景

ドメイン型を置くクラスライブラリが必要になった。ところが API の Docker ビルドは、`MeasurementSystemAPI/` フォルダだけをコンテキストにしていた（`COPY . .`）。そのため別フォルダのプロジェクトを参照すると、イメージをビルドできない。

## 検討した案

| 案 | 内容 | 判断 |
|---|---|---|
| A. API 配下に別プロジェクト | `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain`。API の Docker コンテキストを 1 つ上に広げる | **採用** |
| B. リポジトリ直下に共有プロジェクト | `/MeasurementSystem.Domain`。API と Blazor の両方が参照する最終形 | 見送り。Docker コンテキストをリポジトリ直下に広げる必要がある。さらに Cloud Build トリガーのパス条件（`iac/cicd/app_deploy.tf`）も変わり、`terraform apply` が必要になる |
| C. API プロジェクト内のフォルダ | `MeasurementSystemAPI/Domain/` | 見送り。インフラは変わらないが、別プロジェクトにしないと依存の向きを守れない |

## 決定

案 A を採用する（ユーザー判断）。

- **プロジェクト**: `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain`
  - net8.0、外部パッケージなし（EF Core・ASP.NET Core・BCrypt に依存しない）、`TreatWarningsAsErrors`
- **単体テスト**: `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain.Tests`（xUnit、DB と Docker は不要）
- **API の Docker ビルド**:
  - コンテキストは `MeasurementSystemAPI_Ver1.0.5.1/`、Dockerfile は `-f MeasurementSystemAPI/Dockerfile` で指定する
  - 除外ルールはコンテキスト直下の `.dockerignore` に置く。`appsettings*.json` の除外はそのまま維持する
- **CI**: Cloud Build（`app-ci.yaml`、`app-deploy.yaml`）と GitHub Actions の両方で、ドメインの単体テストを先に実行する

## 影響

- 手元で API のイメージを作るときのコマンドが変わる:
  ```powershell
  cd MeasurementSystemAPI_Ver1.0.5.1
  docker build -f MeasurementSystemAPI/Dockerfile .
  ```
- Cloud Build トリガーのパス条件 `MeasurementSystemAPI_Ver1.0.5.1/**` の範囲内なので、`terraform apply` は不要
- **Blazor から Domain を参照する時点で、案 B への移行を改めて判断する**
  - Blazor の Docker コンテキストも、同じ形で広げる必要がある
  - プロジェクトをリポジトリ直下へ移すなら、トリガーのパス条件を変えて `terraform apply` する
