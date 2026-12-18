# Blazor Server → Blazor Interactive WebAssembly + BFF 移行効果計測レポート

- 計測日: 2026-12-16
- 計測環境: Ubuntu 24.04 (x86_64) / .NET 8.0.34 Runtime (`dotnet publish -c Release`)
- 比較対象:
  - **移行前 (Before)**: `main` ブランチ（Blazor Server / SignalR Circuit 構成）
  - **移行後 (After)**: `feat/review-and-architecture-improvements`（Blazor Interactive WebAssembly `prerender: false` + BFF 構成）

---

## 1. 定量計測結果（同一マシン・同一条件での実測値）

| 計測項目 | Blazor Server（移行前） | Blazor WASM + BFF（移行後） | 差分・効果 |
|---|---:|---:|---|
| **コールドスタート時間** | `1,543 ms` | **`1,003 ms`** | **-35.0% 高速化**（Cloud Run スケールアウト時の応答改善） |
| **サーバーメモリ VmRSS（起動直後）** | `80.3 MB` (`82,212 KB`) | **`68.5 MB`** (`70,116 KB`) | **-14.7% 削減** |
| **サーバーメモリ VmRSS（50リクエスト後）** | `90.5 MB` (`92,624 KB`) | **`78.1 MB`** (`80,004 KB`) | **-13.6% 削減** |
| **50リクエスト合計時間（`GET /`）** | `1,074 ms`（平均 `21.5 ms`） | **`842 ms`**（平均 `16.8 ms`） | **-21.6% 高速化** |
| **初回 HTML ペイロード（`GET /`）** | `4,111 B` | **`1,990 B`** | **-51.6% 軽量化** |
| **SignalR 接続（`/_blazor/negotiate`）** | `200 OK`（常時 WebSocket 必須） | **`404`（完全撤去）** | **サーバー側 Circuit 状態メモリ 0 B / ステートレス化** |
| **WASM 初回ダウンロード（`_framework/`）** | なし（都度 SignalR 通信） | **Brotli `4.06 MB`** / Gzip `5.06 MB` | 2回目以降はブラウザキャッシュにより **0 B** |
| **Publish 成果物サイズ（ディスク）** | `20.9 MB` | `56.5 MB`（非圧縮 + `.br` + `.gz` 含む） | コンテナイメージ増（静的配信コストは軽微） |
| **Release Publish 所要時間** | `2.61 s` | `10.22 s`（IL Trimming + 圧縮含む） | CI ビルド時間 +7.6 秒 |

---

## 2. アーキテクチャおよび現場計測業務への効果

### 改善された点（メリット）
1. **同時接続スケーラビリティの抜本改善（Cloud Run 適性）**
   - Blazor Server では接続ユーザーごとにサーバーメモリ上に SignalR Circuit（DOM 差分ツリー・コンポーネント状態）を保持し続ける必要があり、スティッキーセッションやメモリ上限がボトルネックになっていた。
   - WASM + BFF 化によりサーバーは **完全ステートレス** となり、Cloud Run の自動スケーリングおよびコールドスタート（`-35.0%`）と相性が劇的に向上した。
2. **建築現場での通信不安定・オフライン耐性**
   - Blazor Server は電波の弱い地下・鉄筋コンクリート建物内で SignalR が切断されると即座に「再接続中」となり入力不可・状態喪失が起きていた。
   - WASM 化により UI 操作・自動計算（`HeightMeasurementCalculator`）・入力バリデーション（`WindowMeasurementValidator`）が **ネットワーク往復 0 ms** で端末完結し、`OfflineDraftService` によるオフライン下書き保存・復帰後一括同期が可能になった。
3. **BFF による認証・セキュリティ境界の明確化**
   - IAP JWT / GCP ID トークン付与を `BffApiProxyController` に集約し、WASM クライアントに機密トークンを露出させない構成となった。

### トレードオフと緩和策
- **初回起動時の WASM ダウンロード（Brotli `4.06 MB`）**: 現場出発前の初回読み込み時にキャッシュさせる（将来的に PWA Service Worker 事前キャッシュを追加可能）。また、`.NET wasm-tools` ワークロードを導入した AOT / 最適化ビルドでさらに実行速度を高められる。
- **CI ビルド時間の増加（+7.6 秒）**: Cloud Build / GitHub Actions のキャッシュおよび並列ジョブ構成で十分許容範囲。

---

## 3. 再現コマンド

```bash
# 移行後 (WASM + BFF) のビルド・起動・レスポンス計測
dotnet publish MeasurementApp_BlazorServer/MeasurementApp.Server/MeasurementApp.Server.csproj -c Release -o /tmp/bench-wasm
ASPNETCORE_URLS=http://127.0.0.1:5092 Api__BaseUrl=http://127.0.0.1:5999 dotnet /tmp/bench-wasm/MeasurementApp.Server.dll
```
