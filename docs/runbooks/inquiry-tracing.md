# 問い合わせ対応：OTel のトレース・ログから原因を辿る

利用者から「保存できない」「画面が止まった」などの問い合わせを受けたときの調べ方。

## 1. 利用者に聞くこと

| 項目 | どこにあるか |
|---|---|
| **問い合わせ番号**（例 `K7P2-QX9M`） | 画面右上（タイトルの下）またはナビゲーター画面の右上に表示 |
| 発生したおおよその時刻 | — |
| 操作していた画面と操作内容 | — |

問い合わせ番号は **ブラウザのタブ（Blazor の回路）ごと** に作られる。再読み込みすると変わるので、問題が起きた画面のまま番号を見てもらう。
番号が分からないときは、ユーザー（内部 ID）と時刻で探す（3 章）。

## 2. 問い合わせ番号で探す

### Cloud Trace（Trace Explorer）
1. Cloud Console →「Trace エクスプローラ」を開き、時間範囲を発生時刻の前後に絞る。
2. フィルタに `ms.inquiry_id:K7P2-QX9M` を入れる。
3. 次の 2 種類のスパンが同じトレースにつながって見える。
   - `measurement-app`（Blazor）から API を呼んだスパン（HTTP クライアント）
   - `measurement-api` が受けたリクエストのスパンと、その下の EF Core（SQL）スパン
4. エラーのスパンを開くと、例外のイベント（`exception.type` / `exception.message` / スタックトレース）が見える（`RecordException` を有効にしている）。

### Cloud Logging（ログエクスプローラ）
```
jsonPayload."ms.inquiry_id"="K7P2-QX9M"
```
- API のログは、リクエスト処理中に出たものすべてにこの属性が付く。
- Blazor のログは、画面操作（ボタン・入力）の処理中に出たものに付く。
- ログの `trace` フィールドからトレースへ移動できる。

> 属性名の入り方（`jsonPayload` の下か `labels` の下か）は、OTLP 経由のログの取り込み方で変わる。初回の確認時に実際のログを見て、上のクエリを直すこと。

## 3. 番号が分からないとき

API のリクエストスパンには、認証後に次の属性が付く（個人情報は載せない）。

| 属性 | 中身 |
|---|---|
| `enduser.id` | `m_user.id`（内部 ID） |
| `enduser.role` | `ROLE_WORKER` / `ROLE_MANAGER` |

ユーザー画面で内部 ID を調べ、Trace Explorer で `enduser.id:<ID>` と時刻で絞る。
API の応答には `X-Trace-Id` ヘッダーでトレース ID が返るので、ブラウザ以外から再現したときはその値で直接開ける。

## 4. 載せていないもの

次はトレースにもログにも載せない。調査で必要になったら DB を直接見る。
- メールアドレス、表示名、IAP JWT、署名付き URL
- 寸法などの計測値、写真

## 5. 関連する仕組み

| 場所 | 役割 |
|---|---|
| `MeasurementApp.Server/Observability/InquiryContext.cs` | 問い合わせ番号の生成（回路ごと） |
| `MeasurementApp.Server/Service/Security/ApiClient.cs` | API 呼び出しに `X-Inquiry-Id` を付ける |
| `MeasurementApp.Server/Observability/InquiryCircuitHandler.cs` | 画面操作中のログにスコープを張る |
| `MeasurementSystemAPI/Observability/InquiryTracing.cs` | API のスパン・ログに載せ、`X-Trace-Id` を返す |
| `MeasurementSystemAPI/Security/Iap/Authentication/IapAuthenticationHandler.cs` | `enduser.id` / `enduser.role` を付ける |
| `iac/cloudrun/modules/blazor`（OTel Collector サイドカー） | Blazor のテレメトリを Cloud Trace / Logging へ送る |
