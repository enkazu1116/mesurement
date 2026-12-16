# C# / .NET 品質ハーネス & CI ガイド

AI コーディングエージェントおよび開発者の出力品質を一定に保つための静的解析・フォーマット・アーキテクチャ・テスト・セキュリティ・ミューテーションテスト基盤です。

## Java ツール群との対応表

| カテゴリ | Java エコシステム | 本リポジトリ (C# / .NET) | 設定ファイル / 導入箇所 |
| :--- | :--- | :--- | :--- |
| コーディング規約 | Checkstyle | `.editorconfig` + Roslyn CodeStyle (`EnforceCodeStyleInBuild`) + `Roslynator.Analyzers` | `.editorconfig`, `Directory.Build.props` |
| コンパイル時バグ検出 | Error Prone | `Microsoft.CodeAnalysis.NetAnalyzers` (`latest-recommended`) + `Meziantou.Analyzer` | `Directory.Build.props` |
| Null 安全性 | NullAway + JSpecify | C# Nullable Reference Types (`<Nullable>enable</Nullable>`) + `CS8600`〜`CS8625` | `Directory.Build.props`, `.editorconfig` |
| フォーマッタ | Spotless + google-java-format | `CSharpier` (`dotnet csharpier`) + `dotnet format` | `.config/dotnet-tools.json`, `.csharpierrc.yaml` |
| アーキテクチャテスト | ArchUnit | `NetArchTest.Rules` | `*/ArchitectureTests.cs` |
| 単体テスト | JUnit | `xUnit` | `*.Tests.csproj` |
| カバレッジ | JaCoCo | `Coverlet` (`coverlet.collector`) + `ReportGenerator` | `.config/dotnet-tools.json`, `scripts/harness.sh` |
| ミューテーションテスト | PIT (PITest) | `Stryker.NET` (`dotnet stryker`) | `*/stryker-config.json` |
| コンテナ統合テスト | Testcontainers | `Testcontainers.PostgreSql` + `Respawn` | `MeasurementSystemAPI.Tests` |
| 依存脆弱性検査 | OWASP Dependency-Check | `NuGetAudit` + `dotnet list package --vulnerable --include-transitive` | `Directory.Build.props`, `scripts/harness.sh` |
| セキュリティ静的解析 | Find Security Bugs | `SecurityCodeScan.VS2019` + `SonarAnalyzer.CSharp` + `NetAnalyzers (CA2xxx/CA5xxx)` | `Directory.Build.props`, `.editorconfig` |
| コード品質 / バグパターン | PMD / SpotBugs | `SonarAnalyzer.CSharp` + `Roslynator.Analyzers` + `Meziantou.Analyzer` | `Directory.Build.props` |

## 実行方法

ローカル開発・AI エージェントの自己検証・GitHub Actions CI のすべてで同一のランナーを使用します。

```bash
# 1. 高速チェック（Docker不要: ビルド・静的解析・脆弱性監査・Blazorテスト・Archテスト）
./scripts/harness.sh --mode quick

# 2. CI相当（quick + PostgreSQL Testcontainers統合テスト + カバレッジレポート生成）
./scripts/harness.sh --mode ci

# 3. フル実行（ci + Stryker.NET ミューテーションテスト）
./scripts/harness.sh --mode full

# 厳格モード（警告をエラー扱い / フォーマット不一致をエラー扱い）
./scripts/harness.sh --mode ci --strict --strict-format

# 自動フォーマット実行
dotnet tool restore
dotnet csharpier format MeasurementApp_BlazorServer MeasurementSystemAPI_Ver1.0.5.1
```

## 出力レポート

実行後、`harness-reports/`（`.gitignore` 対象）に以下が出力されます。
- `latest-report.md`: 各ステップの合否・所要時間・CPU / メモリ / Load Average 計測結果
- `latest-metrics.json`: 機械可読な計測メトリクス
- `coverage/index.html`: ReportGenerator による統合カバレッジ HTML レポート
