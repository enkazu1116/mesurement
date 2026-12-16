# ADR-0006 WASM・BFF とドメイン層の統合時に計測業務の検証を優先する

- 状態　提案（実装順とリリース条件は保守担当者との合意前）
- 日付　2026-12-16
- 関連　[業務ルール](0004-domain-rules-2026-12-15.md)、[結合テスト基盤](0005-integration-test-infrastructure.md)、[Quality Harness](../../HARNESS.md)

## 背景

窓サッシの計測値は発注と製造に使われる。保存失敗を見逃すと再訪問が必要になり、誤った寸法が引き渡されると再製造につながる。現場では原則一人が計測し、保守も一人が担う。レビューで毎回すべての画面状態を手作業で再現するのは負担が大きい。

今回の変更では、品質検査の自動化、ドメイン層の新設、Blazor の Interactive WebAssembly（WASM）と BFF への移行、画面分割が別々に進んだ。各 PR の検証範囲が異なるため、これらを組み合わせた状態で何を確認してから現場へ展開するかを決めたい。

## 決定案

**次の開発の区切りを、実ブラウザで「計測 → 保存 → 再読込 → CSV 出力」まで一貫して正しい寸法を確認できる状態に置く。** そのために、全エンティティの ID 型への置換に先立って、計測式と保存結果の検証を優先する。既存のドメイン実装計画のうち順序を変更する範囲は未決定とする。

1. PR #6 の変更を含む WASM 版に、最新の main と PR #2 の変更を統合した候補を用意する。コミットの包含関係を確認し、同じ差分を二重に取り込まない。
2. 計測式と入力条件を UI に依存しない C# の処理に切り出す。WASM は入力状態、確認ダイアログ、表示更新を担当し、API は保存時に業務ルールを検証する。共有する処理に DB やサーバー固有の依存を持ち込まない。
3. 統合候補の同一コミットで Quality Harness、コンテナのビルド、実ブラウザの主要業務テストを行う。結果と対象コミットを PR に残し、保守担当者が再確認できるようにする。

## 理由と検討した案

| 案 | 効果と負担 | 判断 |
|---|---|---|
| 現行の型導入計画を順に完了する | 型の取り違えを防げる。金額への影響が大きい計測式の検証が後になる | 計測に関わる型から段階導入する |
| 各 PR のテストと画面レビューで判断する | 追加の準備が少ない。API と移動後のクライアントの仕様差が残り得る | 個別 PR の確認に利用する |
| 統合後の主要業務を自動検証する | 初期のデータ準備と保守が必要。計算、通信、永続化、出力をまたぐ失敗を再現できる | 最初は一つの部屋と窓に絞って試す |

## レビュー時点の記録

2026-12-16 に確認した GitHub の状態。以下は当時の記録であり、別環境で作業を再開するときは各 PR の現在のマージ先と先端を確認する。

| PR・確認した先端 | 確認した内容 | 統合時の注意 |
|---|---|---|
| [#1](https://github.com/enkazu1116/mesurement/pull/1) `47401f6` | モジュラーモノリスと Vertical Slice の設計案。未マージ | 本ブランチの ADR-0001 と番号が重複する |
| [#2](https://github.com/enkazu1116/mesurement/pull/2) `0badcad` | Domain、Read-Once の PlainPassword、DB 結合テスト修復。未マージ。[CI 成功](https://github.com/enkazu1116/mesurement/actions/runs/49731433057) | API の Docker ビルド基準ディレクトリ変更と新規パスワードの入力規則を引き継ぐ |
| [#3](https://github.com/enkazu1116/mesurement/pull/3) `c12da56` | 静的解析、依存関係監査、テスト、カバレッジを共通化。main にマージ済み。[CI 成功](https://github.com/enkazu1116/mesurement/actions/runs/49724758661) | Mutation Testing は手動選択。通常の CI 成功から実行済みとは判断できない |
| [#4](https://github.com/enkazu1116/mesurement/pull/4) `4eb24d6` | WASM、BFF、Blazing Story。未マージ | main との競合を解消する。モック HTTP の認証転送テストに加えて実ブラウザで確認する |
| [#5](https://github.com/enkazu1116/mesurement/pull/5) `c852db9` | 計測画面などのコンポーネント分割。#4 のブランチにマージ済み | Story で表示状態を再現し、タブレットの縦横で確認する |
| [#6](https://github.com/enkazu1116/mesurement/pull/6) `98447db` | コードビハインド分割、レイアウト共通化、単体テスト。#5 のブランチにマージ済み | #5 取り込み後の変更で、#4 の先端には未反映。[#4 との差分](https://github.com/enkazu1116/mesurement/compare/4eb24d6bf125eaa447b729f35cc1fd24e8f50207...8bd74fa4fbdb76b0f9ecf4fac41c117dd8f5f109)を確認する |

#4〜#6 の PR 本文には個別のビルド・テスト結果がある。レビュー時に各先端の PR 用 GitHub Actions の実行結果は取得できなかった。統合後の実行結果と本番での効果は未確認。

## 統合候補の受け入れ条件

| 観点 | 再現する操作と期待結果 |
|---|---|
| 画面と API の入力規則 | #2 の新規パスワードは最小 8 文字。移動後の [WASM DTO](https://github.com/enkazu1116/mesurement/blob/8bd74fa4fbdb76b0f9ecf4fac41c117dd8f5f109/MeasurementApp_BlazorServer/MeasurementApp.Client/Models/Dto/UserDto.cs#L26) には追加 4 文字・編集 6 文字が残る。追加・変更の境界値、変更なし、既存ユーザー照合を分けて検証する |
| 計算 | [外部高変更時の呼び出し](https://github.com/enkazu1116/mesurement/blob/8bd74fa4fbdb76b0f9ecf4fac41c117dd8f5f109/MeasurementApp_BlazorServer/MeasurementApp.Client/Components/Dialog/WindowLayout/WindowMeasurement/WindowMeasurementList.razor.cs#L272) と [再計算後の状態更新](https://github.com/enkazu1116/mesurement/blob/8bd74fa4fbdb76b0f9ecf4fac41c117dd8f5f109/MeasurementApp_BlazorServer/MeasurementApp.Client/Components/Dialog/WindowLayout/WindowMeasurement/WindowMeasurementList.AutoCalculation.cs#L466) に内部高の参照が残る。内部高と外部高に異なる値を入れ、参照する寸法、未入力時の動作、上書き確認の取消を検証する |
| 保存 | [保存処理](https://github.com/enkazu1116/mesurement/blob/8bd74fa4fbdb76b0f9ecf4fac41c117dd8f5f109/MeasurementApp_BlazorServer/MeasurementApp.Client/Components/Dialog/WindowLayout/WindowMeasurement/WindowMeasurementList.razor.cs#L551) は応答を確認せず変更フラグを解除している。通信断や API エラーでは入力と未保存表示を保持し、再試行成功後にだけ保存済みとする |
| 引き渡し | テスト用の現場で窓を選択し、寸法と写真を登録する。再読込後に窓番号・寸法・写真の対応を確認し、CSV の窓番号と寸法を入力値と照合する |
| 精度 | 「10 mm 以内」から整数保存の可否は決められない。機器の出力、既存の小数値、丸め規則、製造許容差を確認するまで、小数を失う型変更を保留する |

## 影響と効果の測定

| 仮説 | 測定方法 |
|---|---|
| 保守担当者の手動確認が減る | 類似変更ごとにレビュー準備時間、手動確認時間、テストの修復時間を記録する。GitHub Actions と Cloud Build の重複実行時間も調べる |
| WASM 移行で現場の操作が安定する | 同じタブレット・回線・現場データで初回と再訪時の表示時間、通信量、切断後の再入力件数を比較する。Cloud Run のメモリとインスタンス数も同じ負荷で比較する |
| 計測の手戻りが減る | 現場数を母数に計測不備による再訪問率を、発注窓数を母数に寸法起因の不適合率を記録する。原因不明の事例は別集計する |

試行前に対象期間と比較する現場規模をそろえる。テスト保守や追加 CI 費用が削減工数に見合わない場合は、重複検査と実行頻度を見直す。

## 未解決と次の判断

- 本ブランチの ADR-0001〜0005 と [#1 の設計案](https://github.com/enkazu1116/mesurement/pull/1)、[前回の帳票生成案](https://github.com/enkazu1116/mesurement/blob/428eb8f540bac4cad2f00d8dfa1a3f78a3f68f05/docs/adr/0002-cloud-measurement-workflows.md) は番号が重複する。統合時に相互リンクを含めて整理する。今回は既存の番号を保持した。
- 計測式の期待値と寸法精度は誰が承認するか。実機での比較対象、許容待ち時間、試行期間をどう定めるか。
- UI 確認の負担が大きければ Blazing Story の認証付きプレビューと画像差分テストを試す。計算式の回帰検出には Mutation Testing の適用を検討する。
- 現場の再入力や写真不足が多ければ、下書き保存と離脱前チェックを優先する。帳票の転記負担が大きければ、前回の帳票生成案を現場別に限定公開し、手作業時間と追加運用費を比較する。
