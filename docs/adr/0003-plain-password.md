# ADR-0003: 平文パスワードを Read-Once 型 `PlainPassword` で扱う

- 状態: 採用
- 日付: 2026-12-15
- 実装: `MeasurementSystemAPI_Ver1.0.5.1/MeasurementSystem.Domain/Identity/PlainPassword.cs`
- 関連: カタログ RO-1、E-3

## 背景

- 平文パスワードが、DTO の `string` のまま `PasswordHasher` まで流れていた。ログや例外メッセージに混ざる余地があった
- 最小文字数が、作成時は `MinLength(4)`、変更時は `MinLength(6)` で食い違っていた
- BCrypt は 72 バイトより後ろを無視する。それより長いパスワードは、後半を変えても同じものとして照合されてしまう
- DB には、BCrypt 導入前の平文パスワードが残っている可能性がある。`PasswordHasher.Verify` が互換のため平文照合も行っている

## 決定

- `PlainPassword` は Read-Once オブジェクトにする
  - `Consume()` で 1 回だけ値を取り出せる。2 回目は `ValueAlreadyConsumedException`
  - 複数スレッドから呼ばれても、値を受け取れるのは 1 回だけ（`Interlocked.Exchange`）
  - `ToString()` は `****` を返す。JSON の読み書きは `NotSupportedException`。等価比較は提供しない
- 生成方法を用途で 2 つに分ける

  | ファクトリ | 用途 | 規則 |
  |---|---|---|
  | `ForNewPassword` / `TryForNewPassword` | これから保存するパスワード | 必須（空白だけも不可）、**8 文字以上**、**UTF-8 で 72 バイト以下** |
  | `ForVerification` / `TryForVerification` | 保存済みの値と照合する入力 | 必須、1,024 文字以下。最小文字数と 72 バイト制限はかけない |

- 前後の空白は取り除かない（空白もパスワードの一部）
- 文字数の規則は型にだけ置く。API の DTO からは `MinLength` を削除した。ASP.NET Core の自動検証で、日本語メッセージより先に 400 が返るのを避けるため
- Blazor の DTO には、入力欄で早めに知らせるため、同じ 8 文字を `MinLength` で設定する。**最小文字数を変えるときは、`PlainPassword.MinNewPasswordLength` と Blazor の `UserDto.cs` の 2 か所を直す**
- 規則に合わないときは 400 を返す。中身は `ApiErrorResponse { Code = "PASSWORD_INVALID", Message = 日本語メッセージ }`。メッセージに入力値は含めない
- `PasswordHasher.Hash` / `Verify` は `PlainPassword` を受け取り、中で必ず `Consume()` する。照合先が空でも消費する

## 理由

- 最小 8 文字はユーザーの決定（カタログ §6 Q3）
- 照合用に最小文字数をかけないのは、規則を決める前に登録された短いパスワードのユーザーを締め出さないため
- 72 バイト制限を新規登録だけにかけるのも同じ理由
- 用途ごとにファクトリを分けたので、どちらの規則で生成したかが呼び出し側で読み取れる

## 影響

- `IUserService.Authenticate(string, PlainPassword)` にシグネチャが変わった。パスワード認証のエンドポイント自体は 410 で廃止済みで、呼び出し元はない
- .NET の `string` はメモリ上で消去できない。Read-Once は「使い回しとログ混入の防止」であり、メモリから完全に消せるわけではない

## 未解決（次の作業）

- **E-3 `StoredPassword`**: `PasswordHasher.Verify` の中に隠れている「平文も通す」互換挙動を、型で明示する（`BcryptHash` / `LegacyPlaintext` / 未設定）。そのうえで、ログイン時に平文の行を検出して再ハッシュする（`NeedsRehash`）
- 本番データに平文パスワードの行が何件残っているかは未確認
