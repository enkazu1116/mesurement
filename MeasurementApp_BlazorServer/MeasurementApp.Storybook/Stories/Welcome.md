@attribute [CustomPage("Welcome")]

# MeasurementApp UI Catalog

`MeasurementApp.Client` に切り出した Blazor WebAssembly 対応 UI コンポーネントを単体で確認・開発するための **Blazing Story** カタログです。

## 構成
- **MeasurementApp.Server**: .NET 8 Blazor Web App ホスト（Interactive Server + Interactive WebAssembly / Auto 対応）
- **MeasurementApp.Client**: WASM / Auto 対応の再利用 UI コンポーネント群
- **MeasurementApp.Storybook**: Blazing Story による UI コンポーネントカタログ（Radzen Material テーマ適用済み）

## ローカル起動方法
```bash
dotnet run --project MeasurementApp.Storybook/MeasurementApp.Storybook.csproj
```